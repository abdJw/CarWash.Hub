using System.Text;
using CarWash.Hub.Application.Common.Constants;
using CarWash.Hub.Application.Features.DeviceSettings;
using CarWash.Hub.Application.Features.MachineStarts;
using CarWash.Hub.Domain.Entities;
using CarWash.Hub.Domain.Enums;

namespace CarWash.Hub.UnitTests.MachineStarts;

/// <summary>The start command's bytes, when a start is refused, its time limits, and what an answer does.</summary>
public class MachineStartRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 10, 0, 0, TimeSpan.Zero);
    private static readonly MachineStartOptions Options = new();
    private static readonly MachineStartConditions Ready = new(
        IsEnabled: true, IsActive: true, LastHeartbeatAt: Now.AddSeconds(-20), WaterAvailable: true, LastUseAt: null, LastUseSeconds: null);

    [Theory]
    [InlineData(101, "water")]
    [InlineData(102, "soap")]
    [InlineData(103, "minute_water")]
    [InlineData(104, "vacuum")]
    public void The_command_is_the_guide_example_on_one_line(long revision, string service)
    {
        var bytes = DeviceSettingsDocument.WriteStart(revision, service);

        Encoding.ASCII.GetString(bytes).ShouldBe(
            $$"""{"revision":{{revision}},"command":"start_service","service":"{{service}}","mode":"direct"}""");
        bytes.Length.ShouldBeLessThan(DeviceSettingsDocument.MaxBytes);
    }

    [Fact]
    public void A_ready_machine_may_be_started() => Refusal(Ready).ShouldBeNull();

    [Fact]
    public void A_machine_not_switched_on_for_it_is_refused() =>
        Refusal(Ready with { IsEnabled = false }).ShouldBe(ResourceKeys.Starts.NotEnabled);

    [Fact]
    public void A_machine_out_of_service_is_refused() =>
        Refusal(Ready with { IsActive = false }).ShouldBe(ResourceKeys.Starts.MachineInactive);

    [Fact]
    public void A_machine_silent_for_more_than_the_limit_is_offline()
    {
        Refusal(Ready with { LastHeartbeatAt = Now.AddSeconds(-90) }).ShouldBeNull();
        Refusal(Ready with { LastHeartbeatAt = Now.AddSeconds(-91) }).ShouldBe(ResourceKeys.Starts.Offline);
        Refusal(Ready with { LastHeartbeatAt = null }).ShouldBe(ResourceKeys.Starts.Offline, "the earlier firmware never polls");
    }

    [Theory]
    [InlineData("water", true)]
    [InlineData("soap", true)]
    [InlineData("minute_water", true)]
    [InlineData("vacuum", false)]
    public void Without_water_only_the_vacuum_may_start(string service, bool refused) =>
        Refusal(Ready with { WaterAvailable = false }, service).ShouldBe(refused ? ResourceKeys.Starts.NoWater : null);

    [Fact]
    public void A_machine_that_never_reported_water_is_not_refused_for_it() =>
        Refusal(Ready with { WaterAvailable = null }).ShouldBeNull();

    [Fact]
    public void A_machine_still_inside_its_last_run_time_is_running()
    {
        Refusal(Ready with { LastUseAt = Now.AddSeconds(-60), LastUseSeconds = 180 }).ShouldBe(ResourceKeys.Starts.Running);
        Refusal(Ready with { LastUseAt = Now.AddSeconds(-180), LastUseSeconds = 180 }).ShouldBeNull();
        Refusal(Ready with { LastUseAt = Now.AddSeconds(-1), LastUseSeconds = null }).ShouldBeNull("an unknown run time says nothing");
    }

    [Fact]
    public void Time_runs_out_on_a_start_that_is_not_collected_or_not_answered()
    {
        StatusAt(MachineStartStatus.Waiting, expiresAt: Now.AddSeconds(1)).ShouldBe(MachineStartStatus.Waiting);
        StatusAt(MachineStartStatus.Waiting, expiresAt: Now).ShouldBe(MachineStartStatus.Expired);
        StatusAt(MachineStartStatus.Sent, sentAt: Now.AddSeconds(-89)).ShouldBe(MachineStartStatus.Sent);
        StatusAt(MachineStartStatus.Sent, sentAt: Now.AddSeconds(-90)).ShouldBe(MachineStartStatus.NotConfirmed);
        StatusAt(MachineStartStatus.Started, expiresAt: Now.AddDays(-1), sentAt: Now.AddDays(-1)).ShouldBe(MachineStartStatus.Started);
    }

    [Fact]
    public void Only_the_first_answer_to_a_sent_start_counts()
    {
        var command = new MachineStartCommand { Status = MachineStartStatus.Sent, SentAt = Now };

        MachineStartRules.ApplyAnswer(command, MachineStartAnswer.Started, 180, 7, Now).ShouldBeTrue();
        MachineStartRules.ApplyAnswer(command, MachineStartAnswer.Started, 210, 8, Now).ShouldBeFalse();
        MachineStartRules.ApplyAnswer(command, MachineStartAnswer.Busy, null, 9, Now).ShouldBeFalse();

        command.Status.ShouldBe(MachineStartStatus.Started);
        command.DurationSeconds.ShouldBe(180);
        command.AnswerMessageId.ShouldBe(7);
    }

    [Theory]
    [InlineData(MachineStartStatus.NotConfirmed, true)]
    [InlineData(MachineStartStatus.Waiting, false)]
    [InlineData(MachineStartStatus.Expired, false)]
    public void A_late_answer_settles_a_sent_start_but_never_one_that_was_not_sent(MachineStartStatus status, bool settled)
    {
        var command = new MachineStartCommand { Status = status };

        MachineStartRules.ApplyAnswer(command, MachineStartAnswer.Started, 60, 1, Now).ShouldBe(settled);
        command.Status.ShouldBe(settled ? MachineStartStatus.Started : status);
    }

    [Fact]
    public void Any_other_answer_is_a_refusal_with_its_reason()
    {
        var command = new MachineStartCommand { Status = MachineStartStatus.Sent };

        MachineStartRules.ApplyAnswer(command, MachineStartAnswer.CustomerCredit, 180, 1, Now).ShouldBeTrue();

        command.Status.ShouldBe(MachineStartStatus.Refused);
        command.Answer.ShouldBe(MachineStartAnswer.CustomerCredit);
        command.DurationSeconds.ShouldBeNull();
    }

    [Theory]
    [InlineData(DeviceAckStatus.InvalidCommand, MachineStartAnswer.InvalidCommand)]
    [InlineData(DeviceAckStatus.InvalidSettings, MachineStartAnswer.InvalidCommand)]
    [InlineData(DeviceAckStatus.Busy, MachineStartAnswer.Busy)]
    [InlineData(DeviceAckStatus.Saved, MachineStartAnswer.Unknown)]
    [InlineData(DeviceAckStatus.Unchanged, MachineStartAnswer.Unknown)]
    public void A_settings_acknowledgement_never_says_a_service_started(DeviceAckStatus status, MachineStartAnswer answer) =>
        MachineStartRules.AnswerOf(status).ShouldBe(answer);

    [Fact]
    public void Settings_and_starts_share_one_increasing_sequence()
    {
        var row = new MachineDeviceSettings { DesiredRevision = 4, LastCommandRevision = 6, MaxReportedRevision = 5 };

        DeviceSettingsRules.NextRevision(row).ShouldBe(7);
        DeviceSettingsRules.Publish(row, "{}", Now).ShouldBeTrue();
        row.DesiredRevision.ShouldBe(7);
        DeviceSettingsRules.NextRevision(row).ShouldBe(8);

        row.LastCommandRevision = MachineDeviceSettings.MaxRevision;
        DeviceSettingsRules.NextRevision(row).ShouldBeNull();
        DeviceSettingsRules.Publish(row, "{\"a\":1}", Now).ShouldBeFalse();
    }

    private static string? Refusal(MachineStartConditions machine, string service = "water") =>
        MachineStartRules.RefusalOf(machine, DeviceServices.Find(service)!, Now, Options);

    private static MachineStartStatus StatusAt(MachineStartStatus status, DateTimeOffset? expiresAt = null, DateTimeOffset? sentAt = null) =>
        MachineStartRules.StatusAt(status, expiresAt ?? Now.AddMinutes(1), sentAt, Now, Options);
}
