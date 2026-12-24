namespace CarWash.Hub.Domain.Enums;

/// <summary>Where a start requested from the dashboard stands.</summary>
/// <remarks>
/// Layer: Domain. Stored as <c>tinyint</c>. <see cref="Waiting"/> and <see cref="Sent"/> are open: a
/// machine has at most one open start, which a filtered unique index enforces on these two values.
/// </remarks>
public enum MachineStartStatus : byte
{
    /// <summary>Requested; the machine has not polled for it yet.</summary>
    Waiting = 1,

    /// <summary>Handed to the machine in answer to a poll - once, never again. Not evidence that it started.</summary>
    Sent = 2,

    /// <summary>The machine confirmed that the service started.</summary>
    Started = 3,

    /// <summary>The machine refused it; the answer says why.</summary>
    Refused = 4,

    /// <summary>The machine did not poll in time, so it was never sent.</summary>
    Expired = 5,

    /// <summary>Sent, but the machine has not answered in time. A late answer still settles it.</summary>
    NotConfirmed = 6,
}
