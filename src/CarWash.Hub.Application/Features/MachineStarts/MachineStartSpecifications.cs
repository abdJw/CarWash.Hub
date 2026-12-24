using CarWash.Hub.Application.Common.Specifications;
using CarWash.Hub.Domain.Entities;
using CarWash.Hub.Domain.Enums;

namespace CarWash.Hub.Application.Features.MachineStarts;

/// <summary>The starts still in progress, tracked to be updated.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed class OpenStartsSpecification : BaseSpecification<MachineStartCommand>
{
    /// <summary>Builds the specification.</summary>
    /// <param name="machineId">The machine; null for every machine.</param>
    public OpenStartsSpecification(Guid? machineId = null)
        : base(command => command.Status == MachineStartStatus.Waiting || command.Status == MachineStartStatus.Sent)
    {
        if (machineId is { } id)
        {
            AddCriteria(command => command.MachineId == id);
        }

        EnableTracking();
    }
}

/// <summary>The start to hand a machine that polls now, if there is one, tracked to be marked sent.</summary>
/// <remarks>
/// Layer: Application. The machine is checked again: it may have been switched off, taken out of
/// service or deleted since the start was asked for.
/// </remarks>
public sealed class DeliverableStartSpecification : BaseSpecification<MachineStartCommand>
{
    /// <summary>Builds the specification.</summary>
    /// <param name="machineId">The machine polling.</param>
    /// <param name="now">The current time.</param>
    public DeliverableStartSpecification(Guid machineId, DateTimeOffset now)
        : base(command => command.MachineId == machineId
                          && command.Status == MachineStartStatus.Waiting
                          && command.Revision > 0
                          && command.ExpiresAt > now)
    {
        AddCriteria(command => command.Machine.RemoteStartEnabled && command.Machine.IsActive && !command.Machine.IsDeleted);
        EnableTracking();
    }
}

/// <summary>The starts some answers may be about, tracked to be settled.</summary>
/// <remarks>Layer: Application. Matched on both sets; the caller pairs machine and revision.</remarks>
public sealed class StartsByRevisionSpecification : BaseSpecification<MachineStartCommand>
{
    /// <summary>Builds the specification.</summary>
    /// <param name="machineIds">The machines that answered.</param>
    /// <param name="revisions">The revisions they named.</param>
    public StartsByRevisionSpecification(IReadOnlyCollection<Guid> machineIds, IReadOnlyCollection<long> revisions)
        : base(command => command.Revision > 0 && machineIds.Contains(command.MachineId) && revisions.Contains(command.Revision)) =>
        EnableTracking();
}

/// <summary>A machine's latest starts.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed class RecentStartsSpecification : BaseSpecification<MachineStartCommand>
{
    /// <summary>Builds the specification.</summary>
    /// <param name="machineId">The machine.</param>
    /// <param name="take">How many.</param>
    public RecentStartsSpecification(Guid machineId, int take)
        : base(command => command.MachineId == machineId)
    {
        AddOrderBy(command => command.CreatedAt, SortDirection.Descending);
        AddOrderBy(command => command.Id, SortDirection.Descending);
        ApplyPaging(0, take);
    }
}
