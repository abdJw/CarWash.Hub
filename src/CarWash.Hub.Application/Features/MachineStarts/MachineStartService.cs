using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Application.Common.Constants;
using CarWash.Hub.Application.Exceptions;
using CarWash.Hub.Application.Features.Admin;
using CarWash.Hub.Application.Features.Dashboard;
using CarWash.Hub.Application.Features.DeviceSettings;
using CarWash.Hub.Application.Features.Refills;
using CarWash.Hub.Domain.Entities;
using CarWash.Hub.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CarWash.Hub.Application.Features.MachineStarts;

/// <summary>A service to start on a machine, free of charge.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed record StartMachineRequest
{
    /// <summary>Gets the machine.</summary>
    public Guid MachineId { get; init; }

    /// <summary>Gets the service code.</summary>
    public string? Service { get; init; }
}

/// <summary>One start, for the machine page's list.</summary>
/// <param name="Id">The start's key.</param>
/// <param name="Service">The service code.</param>
/// <param name="RequestedAt">When it was asked for.</param>
/// <param name="RequestedBy">Who asked; null when unknown.</param>
/// <param name="Status">Where it stands now.</param>
/// <param name="Answer">What the machine answered.</param>
/// <param name="DurationSeconds">The run time it reported, once started.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record MachineStartDto(
    Guid Id, string Service, DateTimeOffset RequestedAt, string? RequestedBy, MachineStartStatus Status, MachineStartAnswer Answer, int? DurationSeconds);

/// <summary>Starts a machine's services from the dashboard.</summary>
/// <remarks>Layer: Application. Super Admins only: a start is a free wash.</remarks>
public interface IMachineStartService
{
    /// <summary>Asks for a service to be started. The machine collects it at its next poll.</summary>
    /// <param name="request">The machine and the service.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The start's key.</returns>
    Task<Guid> StartAsync(StartMachineRequest request, CancellationToken cancellationToken = default);

    /// <summary>Lists a machine's latest starts, newest first.</summary>
    /// <param name="machineId">The machine.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Up to the latest 10.</returns>
    Task<IReadOnlyList<MachineStartDto>> ListAsync(Guid machineId, CancellationToken cancellationToken = default);
}

/// <summary>The default <see cref="IMachineStartService"/>.</summary>
/// <remarks>
/// Layer: Application.
/// <para>
/// <b>Asking is not starting.</b> This only records the request and wakes the worker, which gives it
/// the machine's next revision; the machine's next settings poll collects it, and only the
/// machine's own answer says that it started.
/// </para>
/// </remarks>
/// <param name="unitOfWork">Data access.</param>
/// <param name="currentUser">The caller.</param>
/// <param name="clock">When the start expires.</param>
/// <param name="trigger">Wakes the worker to issue the revision.</param>
/// <param name="events">Tells open dashboards.</param>
/// <param name="options">The time limits.</param>
/// <param name="localizer">Messages.</param>
/// <param name="logger">Logger.</param>
public sealed class MachineStartService(
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IMessageProcessingTrigger trigger,
    IDashboardEventPublisher events,
    IOptions<MachineStartOptions> options,
    ILocalizationService localizer,
    ILogger<MachineStartService> logger) : IMachineStartService
{
    private const int HistoryLength = 10;

    private readonly MachineStartOptions _options = options.Value;

    /// <inheritdoc />
    public async Task<Guid> StartAsync(StartMachineRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        AdminRules.EnsureSuperAdmin(currentUser);

        var service = DeviceServices.Find(request.Service)
                      ?? throw new ValidationException(
                          nameof(StartMachineRequest.Service),
                          localizer.GetString(ResourceKeys.Validation.Required, localizer.GetString(ResourceKeys.Fields.Service)));

        var machine = await MachineAsync(request.MachineId, cancellationToken).ConfigureAwait(false);
        var now = clock.UtcNow;

        var lastUse = (await unitOfWork.Repository<ServiceUsage, long>()
                .ListAsync(new RecentUsesSpecification(machine.Id, 1), usage => new { usage.OccurredAt, usage.DurationSeconds }, cancellationToken)
                .ConfigureAwait(false))
            .FirstOrDefault();

        var conditions = new MachineStartConditions(
            machine.RemoteStartEnabled, machine.IsActive, machine.LastHeartbeatAt, machine.WaterAvailable, lastUse?.OccurredAt, lastUse?.DurationSeconds);

        if (MachineStartRules.RefusalOf(conditions, service, now, _options) is { } refusal)
        {
            throw new BusinessRuleException(refusal);
        }

        await CloseOverdueAsync(machine.Id, now, cancellationToken).ConfigureAwait(false);

        var command = new MachineStartCommand
        {
            Id = Guid.CreateVersion7(),
            MachineId = machine.Id,
            ServiceCode = service.Code,
            Status = MachineStartStatus.Waiting,
            ExpiresAt = now.AddSeconds(_options.CollectWithinSeconds),
        };
        await unitOfWork.Repository<MachineStartCommand, Guid>().AddAsync(command, cancellationToken).ConfigureAwait(false);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ConflictException)
        {
            // A double click, or another admin at the same moment: the database lets one through.
            unitOfWork.DiscardChanges();
            throw new BusinessRuleException(ResourceKeys.Starts.AlreadyOpen);
        }

        logger.LogInformation(
            "Start {StartId} of {Service} on machine {MachineCode} requested by {UserName}",
            command.Id, command.ServiceCode, machine.Code, currentUser.UserName);

        trigger.Signal();
        events.Publish(new MachineActivityEvent(now, [machine.Id], []));
        return command.Id;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<MachineStartDto>> ListAsync(Guid machineId, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var commands = await unitOfWork.Repository<MachineStartCommand, Guid>()
            .ListAsync(new RecentStartsSpecification(machineId, HistoryLength), cancellationToken)
            .ConfigureAwait(false);

        var userIds = commands.Select(command => command.CreatedBy).OfType<Guid>().Distinct().ToList();
        var names = userIds.Count == 0
            ? []
            : (await unitOfWork.Repository<User, Guid>()
                    .ListAsync(new UsersByIdsSpecification(userIds), user => new { user.Id, user.DisplayName }, cancellationToken)
                    .ConfigureAwait(false))
                .ToDictionary(user => user.Id, user => user.DisplayName);

        var now = clock.UtcNow;
        return
        [
            .. commands.Select(command => new MachineStartDto(
                command.Id,
                command.ServiceCode,
                command.CreatedAt,
                command.CreatedBy is { } by ? names.GetValueOrDefault(by) : null,
                MachineStartRules.StatusAt(command.Status, command.ExpiresAt, command.SentAt, now, _options),
                command.Answer,
                command.DurationSeconds)),
        ];
    }

    // An earlier start whose time ran out only blocks this one until the worker notices, so it is
    // closed here - in its own save, before the new one claims the machine's single open place.
    private async Task CloseOverdueAsync(Guid machineId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var open = await unitOfWork.Repository<MachineStartCommand, Guid>()
            .ListAsync(new OpenStartsSpecification(machineId), cancellationToken)
            .ConfigureAwait(false);

        foreach (var command in open)
        {
            command.Status = MachineStartRules.StatusAt(command.Status, command.ExpiresAt, command.SentAt, now, _options);
            if (MachineStartRules.IsOpen(command.Status))
            {
                throw new BusinessRuleException(ResourceKeys.Starts.AlreadyOpen);
            }
        }

        if (open.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<StartableMachine> MachineAsync(Guid machineId, CancellationToken cancellationToken)
    {
        var machines = await unitOfWork.Machines
            .ListAsync(
                new DashboardMachinesSpecification(MachineAccessScope.AllStations, machineId),
                machine => new StartableMachine(
                    machine.Id,
                    machine.Code,
                    machine.IsActive,
                    machine.RemoteStartEnabled,
                    machine.State != null ? machine.State.LastHeartbeatAt : null,
                    machine.State != null ? machine.State.WaterAvailable : null),
                cancellationToken)
            .ConfigureAwait(false);

        return machines.Count == 1
            ? machines[0]
            : throw NotFoundException.For(localizer.GetString(ResourceKeys.Fields.Machine), machineId);
    }

    private sealed record StartableMachine(
        Guid Id, string Code, bool IsActive, bool RemoteStartEnabled, DateTimeOffset? LastHeartbeatAt, bool? WaterAvailable);
}
