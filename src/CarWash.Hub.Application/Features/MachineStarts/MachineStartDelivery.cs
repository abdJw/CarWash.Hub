using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Application.Exceptions;
using CarWash.Hub.Domain.Entities;
using CarWash.Hub.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace CarWash.Hub.Application.Features.MachineStarts;

/// <summary>A start handed to a machine.</summary>
/// <param name="Revision">The revision it is sent under.</param>
/// <param name="Service">The service code.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record StartToSend(long Revision, string Service);

/// <summary>Hands a waiting start to the machine that polls for it.</summary>
/// <remarks>Layer: Application.</remarks>
public interface IMachineStartDelivery
{
    /// <summary>Takes the machine's waiting start, if it has one; no later call returns it again.</summary>
    /// <param name="machineId">The machine polling.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The start to send, or null.</returns>
    Task<StartToSend?> TakeAsync(Guid machineId, CancellationToken cancellationToken = default);
}

/// <summary>The default <see cref="IMachineStartDelivery"/>.</summary>
/// <remarks>
/// Layer: Application.
/// <para>
/// <b>Recorded as sent before it is sent.</b> A failure between the two loses the start - it ends
/// as not confirmed and can be asked for again - where the other order could run it twice.
/// </para>
/// </remarks>
/// <param name="unitOfWork">Data access.</param>
/// <param name="clock">When it was sent.</param>
/// <param name="events">Tells open dashboards.</param>
/// <param name="logger">Logger.</param>
public sealed class MachineStartDelivery(
    IUnitOfWork unitOfWork,
    IDateTimeProvider clock,
    IDashboardEventPublisher events,
    ILogger<MachineStartDelivery> logger) : IMachineStartDelivery
{
    /// <inheritdoc />
    public async Task<StartToSend?> TakeAsync(Guid machineId, CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;
        var command = await unitOfWork.Repository<MachineStartCommand, Guid>()
            .FirstOrDefaultAsync(new DeliverableStartSpecification(machineId, now), cancellationToken)
            .ConfigureAwait(false);

        if (command is null)
        {
            return null;
        }

        command.Status = MachineStartStatus.Sent;
        command.SentAt = now;

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ConflictException)
        {
            // Another poll took it, or it expired, in this same moment. This poll gets the settings.
            unitOfWork.DiscardChanges();
            return null;
        }

        logger.LogInformation(
            "Start {StartId} of {Service} sent to machine {MachineId} as revision {Revision}",
            command.Id, command.ServiceCode, machineId, command.Revision);

        events.Publish(new MachineActivityEvent(now, [machineId], []));
        return new StartToSend(command.Revision, command.ServiceCode);
    }
}
