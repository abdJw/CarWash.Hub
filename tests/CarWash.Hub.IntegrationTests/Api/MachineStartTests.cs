using System.Net;
using System.Text.Json;
using CarWash.Hub.Application.Common.Constants;
using CarWash.Hub.Application.Exceptions;
using CarWash.Hub.Application.Features.Auth;
using CarWash.Hub.Application.Features.Dashboard;
using CarWash.Hub.Application.Features.Machines;
using CarWash.Hub.Application.Features.MachineStarts;
using CarWash.Hub.Application.Features.Refills;
using CarWash.Hub.Domain.Entities;
using CarWash.Hub.Domain.Enums;
using CarWash.Hub.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarWash.Hub.IntegrationTests.Api;

/// <summary>
/// Starting a service from the dashboard, end to end: who may, what the polling machine is told and
/// how often, and what its answer - or its silence - leaves behind.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class MachineStartTests(DatabaseFixture database) : IAsyncLifetime
{
    private const string NothingToDo = """{"revision":0}""";

    private static readonly AuthenticatedUser Admin = DashboardDriver.User(UserRole.SuperAdmin);

    private HttpClient _client = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public ValueTask InitializeAsync()
    {
        Assert.SkipUnless(database.IsAvailable, database.SkipReason);
        _client = database.SharedApi.CreateClient();
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        _client?.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task A_start_is_sent_once_as_the_guide_writes_it()
    {
        var (id, mac) = await MachineAsync();
        await StartAsync(id, "water");
        (await PollAsync(mac)).ShouldBe(NothingToDo, "the worker has not given it a revision yet");

        await AdvanceAsync();
        using var response = await _client.SendAndDisposeAsync(ApiRequests.Settings(mac));
        var body = await response.Content.ReadAsStringAsync(Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        body.ShouldBe("""{"revision":1,"command":"start_service","service":"water","mode":"direct"}""");
        response.Content.Headers.ContentLength.ShouldBe(body.Length);
        response.Headers.CacheControl!.NoStore.ShouldBeTrue();
        (await PollAsync(mac)).ShouldBe(NothingToDo, "a start is never sent twice");
        (await LatestAsync(id)).Status.ShouldBe(MachineStartStatus.Sent);
    }

    [Fact]
    public async Task Polls_arriving_together_get_one_start_between_them()
    {
        var (id, mac) = await MachineAsync();
        await StartAsync(id, "soap");
        await AdvanceAsync();

        var bodies = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => PollAsync(mac)));

        bodies.Count(body => body.Contains("start_service", StringComparison.Ordinal)).ShouldBe(1);
        bodies.Count(body => body == NothingToDo).ShouldBe(7);
    }

    [Fact]
    public async Task A_start_goes_before_the_settings_and_takes_the_next_revision()
    {
        var (id, mac) = await MachineAsync();
        await using (var context = database.CreateContext())
        {
            context.Set<MachineDeviceSettings>().Add(new MachineDeviceSettings
            {
                Id = id, DesiredRevision = 5, ServicesJson = """{"minute_water":{"price_qirsh":25,"duration_seconds":60}}""", UpdatedAt = DateTimeOffset.UtcNow,
            });
            await context.SaveChangesAsync(Token);
        }

        await StartAsync(id, "vacuum");
        await AdvanceAsync();

        (await PollAsync(mac)).ShouldStartWith("""{"revision":6,"command":"start_service","service":"vacuum",""");
        (await PollAsync(mac)).ShouldStartWith("""{"revision":5,"command":"update_settings",""");
    }

    [Fact]
    public async Task A_confirmed_start_is_one_free_use()
    {
        var (id, mac) = await MachineAsync();
        await database.SharedApi.AsUserAsync<IRefillService, Guid>(
            Admin, refills => refills.RecordAsync(new RecordRefillRequest { MachineId = id, Items = [new RefillLineDto("soap", 100)] }, Token));
        var revision = await SendStartAsync(id, mac, "soap");

        // The same answer twice, as separate messages: the second must not count.
        await PostAsync(mac, ProcessingDriver.StartAck(mac, revision, "started"));
        await PostAsync(mac, ProcessingDriver.StartAck(mac, revision, "started"));

        var start = await LatestAsync(id);
        start.Status.ShouldBe(MachineStartStatus.Started);
        start.DurationSeconds.ShouldBe(90);

        await using var context = database.CreateContext();
        var use = await context.Set<ServiceUsage>().SingleAsync(usage => usage.MachineId == id, Token);
        use.ServiceCode.ShouldBe("soap");
        use.StartedFromWeb.ShouldBeTrue();
        use.SaleAmount.ShouldBe(0m);
        use.PaidAmount.ShouldBe(0m);
        use.DurationSeconds.ShouldBe(90);

        // Zero, not missing: a use without amounts would be valued at the station's price.
        var day = await context.Set<ServiceUsageDaily>().SingleAsync(row => row.MachineId == id, Token);
        (day.UsageCount, day.DevicePricedUses, day.DeviceSalesAmount, day.CashCollectedAmount).ShouldBe((1, 1, 0m, 0m));

        (await context.Set<MachineServiceState>().SingleAsync(state => state.MachineId == id && state.ServiceCode == "soap", Token)).UsedSinceRefill.ShouldBe(1);

        var state = await context.Set<MachineState>().SingleAsync(row => row.Id == id, Token);
        state.TotalUses.ShouldBe(1);
        state.LastUsageAt.ShouldBeNull("a free start must not hide that the machine is not selling");

        var detail = await database.SharedApi.AsUserAsync<IFleetDashboardService, MachineDetailDto>(
            Admin, fleet => fleet.GetMachineAsync(id, DashboardRange.Last24Hours, Token));
        detail.RemoteStartEnabled.ShouldBeTrue();
        detail.RecentUses.ShouldHaveSingleItem().StartedFromWeb.ShouldBeTrue();
    }

    [Fact]
    public async Task A_refused_start_keeps_its_reason_and_is_no_use()
    {
        var (id, mac) = await MachineAsync();
        var revision = await SendStartAsync(id, mac, "soap");

        await PostAsync(mac, ProcessingDriver.StartAck(mac, revision, "customer_credit"));

        var start = await LatestAsync(id);
        start.Status.ShouldBe(MachineStartStatus.Refused);
        start.Answer.ShouldBe(MachineStartAnswer.CustomerCredit);
        (await UsesAsync(id)).ShouldBe(0);
        await StartAsync(id, "soap");
    }

    [Fact]
    public async Task An_answer_to_a_start_never_sent_is_ignored()
    {
        var (id, mac) = await MachineAsync();

        await PostAsync(mac, ProcessingDriver.StartAck(mac, 40, "started"));

        (await UsesAsync(id)).ShouldBe(0);
        await using (var context = database.CreateContext())
        {
            var message = await context.Set<MachineMessage>().Where(row => row.MachineId == id).OrderByDescending(row => row.Id).FirstAsync(Token);
            message.ProcessingStatus.ShouldBe(ProcessingStatus.Ignored);
            message.ProcessingError.ShouldNotBeNull().ShouldContain("40");
        }

        (await SendStartAsync(id, mac, "soap")).ShouldBe(41, "the machine has seen 40, so the next revision is above it");
    }

    [Fact]
    public async Task Firmware_without_web_start_refuses_the_start_not_the_settings()
    {
        var (id, mac) = await MachineAsync();
        var revision = await SendStartAsync(id, mac, "water");

        await PostAsync(mac, ProcessingDriver.SettingsAck(mac, revision, "invalid_command"));

        var start = await LatestAsync(id);
        start.Status.ShouldBe(MachineStartStatus.Refused);
        start.Answer.ShouldBe(MachineStartAnswer.InvalidCommand);
        await using var context = database.CreateContext();
        (await context.Set<MachineDeviceSettings>().SingleAsync(row => row.Id == id, Token)).LastAckStatus.ShouldBe(DeviceAckStatus.None);
    }

    [Fact]
    public async Task A_start_the_machine_does_not_collect_expires_and_is_never_sent()
    {
        var (id, mac) = await MachineAsync();
        await StartAsync(id, "water");
        await AdvanceAsync();
        await using (var context = database.CreateContext())
        {
            await context.Set<MachineStartCommand>().Where(row => row.MachineId == id)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.ExpiresAt, DateTimeOffset.UtcNow.AddSeconds(-1)), Token);
        }

        (await PollAsync(mac)).ShouldBe(NothingToDo);
        (await LatestAsync(id)).Status.ShouldBe(MachineStartStatus.Expired, "shown at once, before the worker records it");

        // It no longer blocks the machine, whether or not the worker has been round.
        await StartAsync(id, "water");
        await using var after = database.CreateContext();
        (await after.Set<MachineStartCommand>().Where(row => row.MachineId == id).OrderBy(row => row.CreatedAt).Select(row => row.Status).ToListAsync(Token))
            .ShouldBe([MachineStartStatus.Expired, MachineStartStatus.Waiting]);
    }

    [Fact]
    public async Task A_start_without_an_answer_is_not_confirmed_until_a_late_one_settles_it()
    {
        var (id, mac) = await MachineAsync();
        var revision = await SendStartAsync(id, mac, "soap");

        await AdvanceAsync(DateTimeOffset.UtcNow.AddSeconds(91));
        (await LatestAsync(id)).Status.ShouldBe(MachineStartStatus.NotConfirmed);
        (await UsesAsync(id)).ShouldBe(0);

        await PostAsync(mac, ProcessingDriver.StartAck(mac, revision, "started"));
        (await LatestAsync(id)).Status.ShouldBe(MachineStartStatus.Started);
        (await UsesAsync(id)).ShouldBe(1);
    }

    [Fact]
    public async Task Only_a_super_admin_may_start_a_machine_or_list_its_starts()
    {
        var (id, _) = await MachineAsync();
        var stationUser = DashboardDriver.User(UserRole.StationUser, await StationOfAsync(id));

        await Should.ThrowAsync<ForbiddenException>(() => StartAsync(id, "water", stationUser));
        await Should.ThrowAsync<ForbiddenException>(() => database.SharedApi.AsUserAsync<IMachineStartService, IReadOnlyList<MachineStartDto>>(
            stationUser, starts => starts.ListAsync(id, Token)));
        (await StartsAsync(id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task A_machine_is_only_started_when_switched_on_online_with_water_and_free()
    {
        var (off, _) = await MachineAsync(enabled: false);
        await RefusedAsync(off, "water", ResourceKeys.Starts.NotEnabled);

        var (dry, _) = await MachineAsync(water: false);
        await RefusedAsync(dry, "soap", ResourceKeys.Starts.NoWater);
        await StartAsync(dry, "vacuum");
        await RefusedAsync(dry, "vacuum", ResourceKeys.Starts.AlreadyOpen);

        var (busy, busyMac) = await MachineAsync();
        await PostAsync(busyMac, ProcessingDriver.Payment(busyMac, "water", 50, 50, durationSeconds: 180));
        await RefusedAsync(busy, "water", ResourceKeys.Starts.Running);

        var (silent, _) = await MachineAsync();
        await using (var context = database.CreateContext())
        {
            await context.Set<MachineState>().Where(row => row.Id == silent)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.LastHeartbeatAt, DateTimeOffset.UtcNow.AddMinutes(-2)), Token);
        }

        await RefusedAsync(silent, "water", ResourceKeys.Starts.Offline);
        await Should.ThrowAsync<ValidationException>(() => StartAsync(silent, "wax"));
        await Should.ThrowAsync<NotFoundException>(() => StartAsync(Guid.NewGuid(), "water"));
    }

    [Fact]
    public async Task Of_two_admins_clicking_together_one_starts_the_machine()
    {
        var (id, _) = await MachineAsync();

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ =>
        {
            try
            {
                await StartAsync(id, "water");
                return null;
            }
            catch (BusinessRuleException refused)
            {
                return refused.MessageKey;
            }
        }));

        results.Count(result => result is null).ShouldBe(1);
        results.Where(result => result is not null).ShouldAllBe(result => result == ResourceKeys.Starts.AlreadyOpen);
        (await StartsAsync(id)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Switching_it_off_stops_a_start_that_was_not_sent_yet()
    {
        var (id, mac) = await MachineAsync();
        await StartAsync(id, "water");
        await AdvanceAsync();

        await SwitchAsync(id, on: false);

        (await PollAsync(mac)).ShouldBe(NothingToDo);
    }

    private static string NewMac() =>
        string.Join(':', Guid.NewGuid().ToByteArray().Take(6).Select(b => b.ToString("X2", System.Globalization.CultureInfo.InvariantCulture)));

    // A machine of the event firmware, online at a station, switched on the way an admin does it.
    private async Task<(Guid Id, string Mac)> MachineAsync(bool water = true, bool enabled = true)
    {
        var mac = NewMac();
        await PostAsync(mac, ProcessingDriver.WaterStatus(mac, water));
        await using var context = database.CreateContext();
        var id = await context.Machines.Where(machine => machine.Code == mac).Select(machine => machine.Id).SingleAsync(Token);
        if (enabled)
        {
            await SwitchAsync(id, on: true);
        }

        return (id, mac);
    }

    private Task<MachineSettingsDto> SwitchAsync(Guid id, bool on) =>
        database.SharedApi.AsUserAsync<IMachineAdminService, MachineSettingsDto>(Admin, async machines =>
        {
            var machine = await machines.GetAsync(id, Token);
            var saved = await machines.UpdateAsync(
                new UpdateMachineRequest
                {
                    Id = id,
                    GasStationId = machine.GasStationId ?? await database.CreateStationAsync(),
                    RemoteStartEnabled = on,
                    RowVersion = machine.RowVersion,
                },
                Token);
            saved.RemoteStartEnabled.ShouldBe(on);
            return saved;
        });

    private Task<Guid> StartAsync(Guid id, string service, AuthenticatedUser? user = null) =>
        database.SharedApi.AsUserAsync<IMachineStartService, Guid>(
            user ?? Admin, starts => starts.StartAsync(new StartMachineRequest { MachineId = id, Service = service }, Token));

    private async Task RefusedAsync(Guid id, string service, string reason) =>
        (await Should.ThrowAsync<BusinessRuleException>(() => StartAsync(id, service))).MessageKey.ShouldBe(reason);

    private async Task<long> SendStartAsync(Guid id, string mac, string service)
    {
        await StartAsync(id, service);
        await AdvanceAsync();
        using var document = JsonDocument.Parse(await PollAsync(mac));
        document.RootElement.GetProperty("command").GetString().ShouldBe("start_service");
        return document.RootElement.GetProperty("revision").GetInt64();
    }

    private async Task AdvanceAsync(DateTimeOffset? at = null)
    {
        await using var scope = database.SharedApi.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IMachineStartProcessor>().AdvanceAsync(at ?? DateTimeOffset.UtcNow, Token);
    }

    private Task<IReadOnlyList<MachineStartDto>> StartsAsync(Guid id) =>
        database.SharedApi.AsUserAsync<IMachineStartService, IReadOnlyList<MachineStartDto>>(Admin, starts => starts.ListAsync(id, Token));

    private async Task<MachineStartDto> LatestAsync(Guid id) => (await StartsAsync(id))[0];

    private async Task<int> UsesAsync(Guid id)
    {
        await using var context = database.CreateContext();
        return await context.Set<ServiceUsage>().CountAsync(usage => usage.MachineId == id, Token);
    }

    private async Task<Guid?> StationOfAsync(Guid id)
    {
        await using var context = database.CreateContext();
        return await context.Machines.Where(machine => machine.Id == id).Select(machine => machine.GasStationId).SingleAsync(Token);
    }

    private async Task<string> PollAsync(string mac)
    {
        using var response = await _client.SendAndDisposeAsync(ApiRequests.Settings(mac));
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.Content.ReadAsStringAsync(Token);
    }

    private async Task PostAsync(string mac, string data)
    {
        using var response = await _client.SendAndDisposeAsync(ApiRequests.Ingest(ApiRequests.Body(mac, data)));
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        await database.SharedApi.ProcessAllPendingAsync();
    }
}
