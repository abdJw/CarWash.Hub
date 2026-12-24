namespace CarWash.Hub.Domain.Enums;

/// <summary>What a machine answered to a start (<c>start_ack.status</c>).</summary>
/// <remarks>Layer: Domain. Stored as <c>tinyint</c>. Only <see cref="Started"/> means the service ran.</remarks>
public enum MachineStartAnswer : byte
{
    /// <summary>No answer yet.</summary>
    None = 0,

    /// <summary><c>started</c>: the service is running.</summary>
    Started = 1,

    /// <summary><c>busy</c>: another service is running.</summary>
    Busy = 2,

    /// <summary><c>no_water</c>: water is not available.</summary>
    NoWater = 3,

    /// <summary><c>customer_credit</c>: a customer has credit in the machine.</summary>
    CustomerCredit = 4,

    /// <summary><c>selection_active</c>: a customer is choosing a service.</summary>
    SelectionActive = 5,

    /// <summary><c>storage_error</c>: the revision could not be saved, so nothing was started.</summary>
    StorageError = 6,

    /// <summary><c>invalid_command</c>: not understood - firmware without web start, or an unknown service.</summary>
    InvalidCommand = 7,

    /// <summary>An answer this server does not know; treated as a refusal, never as started.</summary>
    Unknown = 255,
}
