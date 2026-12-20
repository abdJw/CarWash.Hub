using CarWash.Hub.Domain.Entities.Site;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Hub.Persistence.Configurations.Site;

/// <summary>Maps <see cref="ContactRequest"/> to <c>site.contact_requests</c>.</summary>
/// <remarks>
/// Layer: Persistence. The indexes serve the dashboard's status tabs and the per-phone and per-IP
/// daily limits the public form enforces.
/// </remarks>
public sealed class ContactRequestConfiguration : IEntityTypeConfiguration<ContactRequest>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ContactRequest> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("contact_requests", SiteSchema.Name, table => table.HasCheckConstraint("ck_contact_requests_status", "status IN (1, 2, 3, 4, 5)"));
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).UseIdentityColumn();
        builder.Property(r => r.Name).HasMaxLength(ContactRequest.NameMaxLength).IsRequired();
        builder.Property(r => r.Phone).HasMaxLength(ContactRequest.PhoneMaxLength).IsRequired();
        builder.Property(r => r.PhoneDigits).HasMaxLength(ContactRequest.PhoneDigitsMaxLength).IsUnicode(false).IsRequired();
        builder.Property(r => r.TopicText).HasMaxLength(ContactRequest.TopicMaxLength).IsRequired();
        builder.Property(r => r.Message).HasMaxLength(ContactRequest.MessageMaxLength);
        builder.Property(r => r.Language).HasMaxLength(2).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(r => r.IpAddress).HasMaxLength(ContactRequest.IpAddressMaxLength).IsUnicode(false).IsRequired();
        builder.Property(r => r.UserAgent).HasMaxLength(ContactRequest.UserAgentMaxLength);
        builder.Property(r => r.Status).HasConversion<byte>().IsRequired();
        builder.Property(r => r.AdminNote).HasMaxLength(ContactRequest.NoteMaxLength);

        builder.HasIndex(r => new { r.Status, r.Id }).HasDatabaseName("ix_contact_requests_status_id");
        builder.HasIndex(r => new { r.PhoneDigits, r.CreatedAt }).HasDatabaseName("ix_contact_requests_phone_digits_created_at");
        builder.HasIndex(r => new { r.IpAddress, r.CreatedAt }).HasDatabaseName("ix_contact_requests_ip_address_created_at");
    }
}
