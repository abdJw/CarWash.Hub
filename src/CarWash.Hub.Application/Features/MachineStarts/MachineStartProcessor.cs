using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Application.Exceptions;
using CarWash.Hub.Application.Features.DeviceSettings;
using CarWash.Hub.Domain.Entities;
using CarWash.Hub.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CarWash.Hub.Application.Features.MachineStarts;

/// <summary>Moves open starts on: gives new ones a revision, and closes those whose time ran out.</summary>
/// <remarks>Layer: Application. Run by the processing worker only - the single issuer of revisions.</remarks>
public interface IMachineStartProcessor
{
    /// <summary>Moves every open start on.</summary>
    /// <param name="now">The current time.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The machines whose start changed.</returns>
    Task<IReadOnlyList<Guid>> AdvanceAsync(DateTimeOffset now, CancellationToken cancellationToken = default);
}

/// <summary>The default <see cref="IMachineStartProcessor"/>.</summary>
/// <remarks>
/// Layer: Application. Answers are applied by the message processor; this handles what happens
/// without one.
/// </remarks>
/// <param name="unitOfWork">Data access.</param>
/// <param name="events">Tells open dashboards which machines changed.</param>
/// <param name="options">The time limits.</param>
/// <param name="logger">Logger.</param>
public sealed class MachineStartProcessor(
    IUnitOfWork unitOfWork,
    IDashboardEventPublisher events,
    IOptions<MachineStartOptions> options,
    ILogger<MachineStartProcessor> logger) : IMachineStartProcessor
{
    // A poll may take a start while this runs. The second attempt then sees it as sent.
    private const int MaxAttempts = 3;

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> AdvanceAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var changed = await AdvanceOnceAsync(now, cancellationToken).ConfigureAwait(false);
                if (changed.Count > 0)
                {
                    events.Publish(new MachineActivityEvent(now, changed, []));
                }

                return changed;
            }
            catch (ConflictException) when (attempt < MaxAttempts)
            {
                // Read everything again below.
            }
            finally
            {
                unitOfWork.DiscardChanges();
            }
        }
    }

    private async Task<IReadOnlyList<Guid>> AdvanceOnceAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var open = await unitOfWork.Repository<MachineStartCommand, Guid>()
            .ListAsync(new OpenStartsSpecification(), cancellationToken)
            .ConfigureAwait(false);

        var changed = new List<Guid>();
        var unnumbered = new List<MachineStartCommand>();

        foreach (var command in open)
        {
            var status = MachineStartRules.StatusAt(command.Status, command.ExpiresAt, command.SentAt, now, options.Value);
            if (status != command.Status)
            {
                command.Status = status;
                changed.Add(command.MachineId);
                logger.LogInformation("Start {StartId} on machine {MachineId} ended as {Status}", command.Id, command.MachineId, status);
            }
            else if (command.Revision == 0)
            {
                unnumbered.Add(command);
            }
        }

        if (unnumbered.Count > 0)
        {
            await IssueRevisionsAsync(unnumbered, now, cancellationToken).ConfigureAwait(false);
            changed.AddRange(unnumbered.Where(command => command.Revision > 0).Select(command => command.MachineId));
        }

        if (changed.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return changed;
    }

    private async Task IssueRevisionsAsync(List<MachineStartCommand> commands, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var repository = unitOfWork.Repository<MachineDeviceSettings, Guid>();
        var rows = (await repository
                .ListAsync(new DeviceSettingsRowsSpecification([.. commands.Select(command => command.MachineId)]), cancellationToken)
                .ConfigureAwait(false))
            .ToDictionary(row => row.Id);

        foreach (var command in commands)
        {
            if (!rows.TryGetValue(command.MachineId, out var row))
            {
                row = new MachineDeviceSettings { Id = command.MachineId };
                await repository.AddAsync(row, cancellationToken).ConfigureAwait(false);
            }

            // Out of revisions - four billion of them - the start simply expires.
            if (DeviceSettingsRules.NextRevision(row) is { } revision)
            {
                command.Revision = revision;
                row.LastCommandRevision = revision;
                row.UpdatedAt = now;
            }
        }
    }
}
