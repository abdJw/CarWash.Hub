using System.Globalization;
using CarWash.Hub.Domain.Entities;
using CarWash.Hub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Hub.Persistence.Configurations;

/// <summary>Maps <see cref="MachineStartCommand"/> to the <c>machine_start_commands</c> table.</summary>
/// <remarks>Layer: Persistence.</remarks>
public sealed class MachineStartCommandConfiguration : IEntityTypeConfiguration<MachineStartCommand>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MachineStartCommand> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var max = MachineDeviceSettings.MaxRevision.ToString(CultureInfo.InvariantCulture);

        builder.ToTable("machine_start_commands", table =>
        {
            table.HasCheckConstraint("ck_machine_start_commands_revision", $"revision BETWEEN 0 AND {max}");
            table.HasCheckConstraint("ck_machine_start_commands_duration_seconds", "duration_seconds IS NULL OR duration_seconds > 0");
        });

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.ServiceCode).HasMaxLength(ServiceDefinition.CodeMaxLength).IsUnicode(false).IsRequired();
        builder.Property(c => c.Status).HasConversion<byte>().IsRequired();
        builder.Property(c => c.Answer).HasConversion<byte>().IsRequired();

        builder.HasOne(c => c.Machine)
            .WithMany()
            .HasForeignKey(c => c.MachineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ServiceDefinition>()
            .WithMany()
            .HasForeignKey(c => c.ServiceCode)
            .HasPrincipalKey(s => s.Code)
            .OnDelete(DeleteBehavior.Restrict);

        // One open start per machine, whatever races: a double click, two admins, two tabs. Also what
        // every settings poll looks in, so it stays as small as the number of open starts.
        builder.HasIndex(c => c.MachineId)
            .IsUnique()
            .HasFilter($"[status] IN ({(byte)MachineStartStatus.Waiting}, {(byte)MachineStartStatus.Sent})")
            .HasDatabaseName("ix_machine_start_commands_machine_id_open");

        // An answer names its revision; never two starts under one.
        builder.HasIndex(c => new { c.MachineId, c.Revision })
            .IsUnique()
            .HasFilter("[revision] > 0")
            .HasDatabaseName("ix_machine_start_commands_machine_id_revision");

        // The machine page's list, latest first.
        builder.HasIndex(c => new { c.MachineId, c.CreatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("ix_machine_start_commands_machine_id_created_at");
    }
}
