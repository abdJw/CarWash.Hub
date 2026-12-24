using CarWash.Hub.Application.Common.Constants;
using CarWash.Hub.Application.Features.DeviceSettings;
using CarWash.Hub.Domain.Entities;
using CarWash.Hub.Domain.Enums;

namespace CarWash.Hub.Application.Features.MachineStarts;

/// <summary>The time limits on a start from the dashboard.</summary>
/// <remarks>Layer: Application. Bound to the <c>MachineStart</c> configuration section.</remarks>
public sealed class MachineStartOptions
{
    /// <summary>The configuration section this binds to.</summary>
    public const string SectionName = "MachineStart";

    /// <summary>
    /// Gets or sets how long a start waits for the machine's next poll, in seconds. Short on purpose:
    /// the machine must not start minutes later, when whoever asked has walked away. Machines poll
    /// about every 15 seconds, so this allows a few missed polls.
    /// </summary>
    public int CollectWithinSeconds { get; set; } = 60;

    /// <summary>Gets or sets how long after it was sent a start waits for the machine's answer, in seconds.</summary>
    public int ConfirmWithinSeconds { get; set; } = 90;

    /// <summary>
    /// Gets or sets how recently the machine must have reported for a start to be accepted, in
    /// seconds. Machines report about every 30 seconds.
    /// </summary>
    public int OnlineWithinSeconds { get; set; } = 90;
}

/// <summary>What the server knows of a machine when a start is asked for.</summary>
/// <param name="IsEnabled">Whether starting from the dashboard is switched on for it.</param>
/// <param name="IsActive">Whether it is in service.</param>
/// <param name="LastHeartbeatAt">When it last reported; null for firmware that does not.</param>
/// <param name="WaterAvailable">Whether it last reported water; null if it never said.</param>
/// <param name="LastUseAt">When a service last started on it.</param>
/// <param name="LastUseSeconds">That use's run time, if known.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record MachineStartConditions(
    bool IsEnabled, bool IsActive, DateTimeOffset? LastHeartbeatAt, bool? WaterAvailable, DateTimeOffset? LastUseAt, int? LastUseSeconds);

/// <summary>When a start may be asked for, where it stands, and what an answer does to it.</summary>
/// <remarks>Layer: Application. Pure.</remarks>
public static class MachineStartRules
{
    /// <summary>Whether a start is still in progress, so the machine cannot be given another.</summary>
    /// <param name="status">The start's status.</param>
    /// <returns><see langword="true"/> while waiting or sent.</returns>
    public static bool IsOpen(MachineStartStatus status) => status is MachineStartStatus.Waiting or MachineStartStatus.Sent;

    /// <summary>Says where a start stands now, whether or not the worker has recorded its time running out.</summary>
    /// <param name="status">The stored status.</param>
    /// <param name="expiresAt">Until when it may be sent.</param>
    /// <param name="sentAt">When it was sent.</param>
    /// <param name="now">The current time.</param>
    /// <param name="options">The time limits.</param>
    /// <returns>The status as of <paramref name="now"/>.</returns>
    public static MachineStartStatus StatusAt(
        MachineStartStatus status, DateTimeOffset expiresAt, DateTimeOffset? sentAt, DateTimeOffset now, MachineStartOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return status switch
        {
            MachineStartStatus.Waiting when expiresAt <= now => MachineStartStatus.Expired,
            MachineStartStatus.Sent when sentAt is null || sentAt.Value.AddSeconds(options.ConfirmWithinSeconds) <= now => MachineStartStatus.NotConfirmed,
            _ => status,
        };
    }

    /// <summary>Says why a service cannot be started now, as far as the server can tell.</summary>
    /// <param name="machine">What the server knows of the machine.</param>
    /// <param name="service">The service asked for.</param>
    /// <param name="now">The current time.</param>
    /// <param name="options">The time limits.</param>
    /// <returns>The resource key of the reason; null when the start may be sent.</returns>
    /// <remarks>
    /// The machine has the last word: a customer's credit or a selection in progress is known only
    /// there, and it checks everything again before starting.
    /// </remarks>
    public static string? RefusalOf(MachineStartConditions machine, DeviceService service, DateTimeOffset now, MachineStartOptions options)
    {
        ArgumentNullException.ThrowIfNull(machine);
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(options);

        if (!machine.IsEnabled)
        {
            return ResourceKeys.Starts.NotEnabled;
        }

        if (!machine.IsActive)
        {
            return ResourceKeys.Starts.MachineInactive;
        }

        if (machine.LastHeartbeatAt is not { } heartbeat || now - heartbeat > TimeSpan.FromSeconds(options.OnlineWithinSeconds))
        {
            return ResourceKeys.Starts.Offline;
        }

        if (service.NeedsWater && machine.WaterAvailable == false)
        {
            return ResourceKeys.Starts.NoWater;
        }

        return machine is { LastUseAt: { } usedAt, LastUseSeconds: { } seconds } && usedAt.AddSeconds(seconds) > now
            ? ResourceKeys.Starts.Running
            : null;
    }

    /// <summary>Settles a start with the machine's answer.</summary>
    /// <param name="command">The start.</param>
    /// <param name="answer">What the machine said.</param>
    /// <param name="durationSeconds">The run time it reported, if any.</param>
    /// <param name="messageId">The message the answer came in.</param>
    /// <param name="receivedAt">When it arrived.</param>
    /// <returns>
    /// <see langword="true"/> if this answer settled it; false when it was settled already, or was
    /// never sent - so a repeated answer can never count a second use.
    /// </returns>
    /// <remarks>A start given up on as not confirmed is still settled by a late answer: that is the truth arriving.</remarks>
    public static bool ApplyAnswer(
        MachineStartCommand command, MachineStartAnswer answer, int? durationSeconds, long messageId, DateTimeOffset receivedAt)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.Status is not (MachineStartStatus.Sent or MachineStartStatus.NotConfirmed) || answer == MachineStartAnswer.None)
        {
            return false;
        }

        var started = answer == MachineStartAnswer.Started;
        command.Status = started ? MachineStartStatus.Started : MachineStartStatus.Refused;
        command.Answer = answer;
        command.DurationSeconds = started ? durationSeconds : null;
        command.AnswerMessageId = messageId;
        command.AnsweredAt = receivedAt;
        return true;
    }

    /// <summary>
    /// Reads a <c>settings_ack</c> that names a start's revision - how firmware without web start may
    /// answer a command it does not know.
    /// </summary>
    /// <param name="status">The acknowledgement's status.</param>
    /// <returns>The answer; never <see cref="MachineStartAnswer.Started"/>, which only a <c>start_ack</c> can say.</returns>
    public static MachineStartAnswer AnswerOf(DeviceAckStatus status) => status switch
    {
        DeviceAckStatus.Busy => MachineStartAnswer.Busy,
        DeviceAckStatus.StorageError => MachineStartAnswer.StorageError,
        DeviceAckStatus.InvalidCommand or DeviceAckStatus.InvalidSettings or DeviceAckStatus.InvalidJson => MachineStartAnswer.InvalidCommand,
        _ => MachineStartAnswer.Unknown,
    };
}
