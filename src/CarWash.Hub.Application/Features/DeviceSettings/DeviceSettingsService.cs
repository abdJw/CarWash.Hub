using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Application.Common.Constants;
using CarWash.Hub.Application.Features.Ingestion;
using CarWash.Hub.Application.Features.MachineStarts;
using CarWash.Hub.Domain.Entities;
using FluentValidation;

namespace CarWash.Hub.Application.Features.DeviceSettings;

/// <summary>A machine's settings poll: <c>GET /api/v1/settings?machineId=…</c>.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed record DeviceSettingsQuery
{
    /// <summary>Gets the machine asking - its MAC address, as it sends it in every message.</summary>
    public string? MachineId { get; init; }
}

/// <summary>Answers a machine's settings poll.</summary>
/// <remarks>Layer: Application.</remarks>
public interface IDeviceSettingsService
{
    /// <summary>
    /// Returns what a polling machine is told, as the bytes to send it: a service to start, once, if
    /// one is waiting for it, and otherwise the settings it should run.
    /// </summary>
    /// <param name="query">The poll, already validated by <see cref="DeviceSettingsQueryValidator"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The document; <c>{"revision":0}</c> when the machine has no desired settings.</returns>
    Task<ReadOnlyMemory<byte>> GetDocumentAsync(DeviceSettingsQuery query, CancellationToken cancellationToken = default);
}

/// <summary>The default <see cref="IDeviceSettingsService"/>.</summary>
/// <remarks>
/// Layer: Application.
/// <para>
/// <b>A read, but for a start.</b> The answer is whatever the worker last issued: one cached machine
/// lookup and two rows read by key, every 15 seconds per machine. An unknown machine is not
/// registered by asking, and is simply told there is nothing to apply - a normal case, never a 404.
/// </para>
/// <para>
/// <b>A waiting start goes first, once.</b> It is only good for a minute, and the settings are there
/// again at the next poll.
/// </para>
/// <para>
/// The machine identifier is not a credential: anyone holding the fleet's key can read any
/// machine's settings. They are prices and run times, nothing secret, and writing still needs the
/// dashboard.
/// </para>
/// </remarks>
/// <param name="unitOfWork">Data access.</param>
/// <param name="starts">Hands over a waiting start.</param>
public sealed class DeviceSettingsService(IUnitOfWork unitOfWork, IMachineStartDelivery starts) : IDeviceSettingsService
{
    /// <inheritdoc />
    public async Task<ReadOnlyMemory<byte>> GetDocumentAsync(DeviceSettingsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var code = query.MachineId?.Trim()
            ?? throw new ArgumentException("MachineId is required.", nameof(query));

        if (await unitOfWork.Machines.FindRegistrationAsync(code, cancellationToken).ConfigureAwait(false) is not { } machine)
        {
            return DeviceSettingsDocument.NoSettings;
        }

        if (await starts.TakeAsync(machine.Id, cancellationToken).ConfigureAwait(false) is { } start)
        {
            return DeviceSettingsDocument.WriteStart(start.Revision, start.Service);
        }

        var rows = await unitOfWork.Repository<MachineDeviceSettings, Guid>()
            .ListAsync(
                new DeviceSettingsRowsSpecification([machine.Id], tracked: false),
                row => new { row.DesiredRevision, row.ServicesJson },
                cancellationToken)
            .ConfigureAwait(false);

        return rows.Count == 1 && rows[0] is { DesiredRevision: > 0, ServicesJson: { } json }
            ? DeviceSettingsDocument.Write(rows[0].DesiredRevision, json)
            : DeviceSettingsDocument.NoSettings;
    }
}

/// <summary>Validates a settings poll.</summary>
/// <remarks>
/// Layer: Application. Run by the Api's <c>ValidationFilter</c>. The firmware always sends its own
/// MAC address, so a refusal here is a configuration error - which is what a 400 means to it.
/// </remarks>
public sealed class DeviceSettingsQueryValidator : AbstractValidator<DeviceSettingsQuery>
{
    /// <summary>Builds the rules.</summary>
    /// <param name="localizer">Resolves messages in the caller's language.</param>
    public DeviceSettingsQueryValidator(ILocalizationService localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        RuleFor(query => query.MachineId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(_ => localizer.GetString(ResourceKeys.Validation.Required, localizer.GetString(ResourceKeys.Fields.MachineId)))
            .Must(machineId => MachineIdRules.IsValid(machineId!.Trim()))
            .WithMessage(query => localizer.GetString(
                ResourceKeys.Ingestion.MachineIdInvalid,
                query.MachineId!.Length <= 40 ? query.MachineId : query.MachineId[..40] + "…",
                MachineIdRules.MaxLength))
            .OverridePropertyName("machineId");
    }
}
