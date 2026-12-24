using CarWash.Hub.Domain.Common;
using CarWash.Hub.Domain.Enums;

namespace CarWash.Hub.Domain.Entities;

/// <summary>
/// A service started from the dashboard: who asked, for what, and what the machine made of it.
/// </summary>
/// <remarks>
/// Layer: Domain.
/// <para>
/// <b>Free, and at most once.</b> The machine runs the service without payment, so a start is handed
/// out in answer to one poll only, within a minute of being asked for. A reply lost on the way
/// means the service does not start and the start ends as <see cref="MachineStartStatus.NotConfirmed"/>:
/// asking again is safe, running twice would not be.
/// </para>
/// <para>
/// <b>Three writers, one row version.</b> The dashboard creates it, the settings poll marks it sent
/// and the processing worker does the rest. The row version is what makes "sent once" true when two
/// polls arrive together, or one arrives as the start expires.
/// </para>
/// <para><see cref="AuditableEntity{TKey}.CreatedBy"/> is who asked for it.</para>
/// </remarks>
public class MachineStartCommand : AuditableEntity<Guid>, IHasRowVersion
{
    /// <summary>Gets or sets the machine to start.</summary>
    public Guid MachineId { get; set; }

    /// <summary>Gets or sets the machine to start.</summary>
    public Machine Machine { get; set; } = null!;

    /// <summary>Gets or sets the service to start.</summary>
    public string ServiceCode { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the revision the machine is sent it under, from the same sequence as its settings
    /// (see <see cref="MachineDeviceSettings.LastCommandRevision"/>); 0 until the worker issues it.
    /// </summary>
    public long Revision { get; set; }

    /// <summary>Gets or sets where it stands.</summary>
    public MachineStartStatus Status { get; set; } = MachineStartStatus.Waiting;

    /// <summary>Gets or sets until when it may be sent, in UTC.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>Gets or sets when it was handed to the machine, in UTC; null until then.</summary>
    public DateTimeOffset? SentAt { get; set; }

    /// <summary>Gets or sets what the machine answered.</summary>
    public MachineStartAnswer Answer { get; set; }

    /// <summary>Gets or sets when the answer arrived, in UTC.</summary>
    public DateTimeOffset? AnsweredAt { get; set; }

    /// <summary>Gets or sets the message the answer came in.</summary>
    public long? AnswerMessageId { get; set; }

    /// <summary>Gets or sets the run time the machine reported, in seconds; null when it did not start or did not say.</summary>
    public int? DurationSeconds { get; set; }

    /// <inheritdoc />
    public byte[] RowVersion { get; set; } = [];
}
