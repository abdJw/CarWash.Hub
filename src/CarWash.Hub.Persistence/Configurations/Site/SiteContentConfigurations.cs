using System.Globalization;
using CarWash.Hub.Domain.Entities.Site;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Hub.Persistence.Configurations.Site;

/// <summary>Maps <see cref="SiteSection"/> to <c>site.sections</c>.</summary>
/// <remarks>Layer: Persistence. The rowversion comes from the <c>IHasRowVersion</c> convention.</remarks>
public sealed class SiteSectionConfiguration : IEntityTypeConfiguration<SiteSection>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SiteSection> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("sections", SiteSchema.Name);
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.Key).HasMaxLength(SiteSection.KeyMaxLength).IsUnicode(false).IsRequired();
        builder.Property(s => s.IsVisible).HasDefaultValue(true).IsRequired();
        builder.HasIndex(s => s.Key).IsUnique().HasDatabaseName("ix_sections_key");
    }
}

/// <summary>Maps <see cref="SiteText"/> to <c>site.texts</c>.</summary>
/// <remarks>Layer: Persistence.</remarks>
public sealed class SiteTextConfiguration : IEntityTypeConfiguration<SiteText>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SiteText> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("texts", SiteSchema.Name);
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.Key).HasMaxLength(SiteText.KeyMaxLength).IsUnicode(false).IsRequired();
        builder.Property(t => t.Value).HasMaxLength(SiteText.ValueMaxLength).IsRequired();
        builder.Property(t => t.ValueAr).HasMaxLength(SiteText.ValueMaxLength).IsRequired();

        // Unique including soft-deleted rows: a key is one slot of the design, never two rows.
        builder.HasIndex(t => t.Key).IsUnique().HasDatabaseName("ix_texts_key");
    }
}

/// <summary>Maps <see cref="SiteListItem"/> to <c>site.list_items</c>.</summary>
/// <remarks>
/// Layer: Persistence. A parent is never removed while it has children: the service soft-deletes the
/// children first, and <c>Restrict</c> keeps EF from orphaning them silently.
/// </remarks>
public sealed class SiteListItemConfiguration : IEntityTypeConfiguration<SiteListItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SiteListItem> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("list_items", SiteSchema.Name, table => table.HasCheckConstraint("ck_list_items_status", "status IS NULL OR status IN (1, 2, 3)"));
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.ListKey).HasMaxLength(SiteListItem.ListKeyMaxLength).IsUnicode(false).IsRequired();
        builder.Property(i => i.Title).HasMaxLength(SiteListItem.TitleMaxLength).IsRequired();
        builder.Property(i => i.TitleAr).HasMaxLength(SiteListItem.TitleMaxLength).IsRequired();
        builder.Property(i => i.Subtitle).HasMaxLength(SiteListItem.SubtitleMaxLength);
        builder.Property(i => i.SubtitleAr).HasMaxLength(SiteListItem.SubtitleMaxLength);
        builder.Property(i => i.Detail).HasMaxLength(SiteListItem.DetailMaxLength);
        builder.Property(i => i.DetailAr).HasMaxLength(SiteListItem.DetailMaxLength);
        builder.Property(i => i.Value).HasMaxLength(SiteListItem.ValueMaxLength);
        builder.Property(i => i.Number).HasPrecision(9, 3);
        builder.Property(i => i.Status).HasConversion<byte>();
        builder.Property(i => i.IsVisible).HasDefaultValue(true).IsRequired();

        builder.HasOne<SiteListItem>()
            .WithMany()
            .HasForeignKey(i => i.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => new { i.ListKey, i.SortOrder }).HasDatabaseName("ix_list_items_list_key_sort_order");
    }
}

/// <summary>Maps <see cref="SiteGovernorate"/> to <c>site.governorates</c>.</summary>
/// <remarks>Layer: Persistence.</remarks>
public sealed class SiteGovernorateConfiguration : IEntityTypeConfiguration<SiteGovernorate>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SiteGovernorate> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("governorates", SiteSchema.Name, table =>
        {
            table.HasCheckConstraint("ck_governorates_map_label_x", "map_label_x BETWEEN 0 AND 100");
            table.HasCheckConstraint("ck_governorates_map_label_y", "map_label_y BETWEEN 0 AND 100");
        });
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();
        builder.Property(g => g.Slug).HasMaxLength(SiteGovernorate.SlugMaxLength).IsUnicode(false).IsRequired();
        builder.Property(g => g.Name).HasMaxLength(SiteGovernorate.NameMaxLength).IsRequired();
        builder.Property(g => g.NameAr).HasMaxLength(SiteGovernorate.NameMaxLength).IsRequired();
        builder.Property(g => g.MapLabelX).HasPrecision(5, 2);
        builder.Property(g => g.MapLabelY).HasPrecision(5, 2);
        builder.Property(g => g.IsVisible).HasDefaultValue(true).IsRequired();
        builder.HasIndex(g => g.Slug).IsUnique().HasDatabaseName("ix_governorates_slug");
    }
}

/// <summary>Maps <see cref="SiteLocation"/> to <c>site.locations</c>.</summary>
/// <remarks>Layer: Persistence. No relation to <c>dbo.gas_stations</c>, on purpose.</remarks>
public sealed class SiteLocationConfiguration : IEntityTypeConfiguration<SiteLocation>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SiteLocation> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("locations", SiteSchema.Name, table =>
        {
            table.HasCheckConstraint("ck_locations_status", "status IN (1, 2, 3)");
            table.HasCheckConstraint("ck_locations_map_x", "map_x BETWEEN 0 AND 100");
            table.HasCheckConstraint("ck_locations_map_y", "map_y BETWEEN 0 AND 100");
            table.HasCheckConstraint("ck_locations_latitude", "latitude IS NULL OR latitude BETWEEN -90 AND 90");
            table.HasCheckConstraint("ck_locations_longitude", "longitude IS NULL OR longitude BETWEEN -180 AND 180");
        });
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();
        builder.Property(l => l.Name).HasMaxLength(SiteLocation.NameMaxLength).IsRequired();
        builder.Property(l => l.NameAr).HasMaxLength(SiteLocation.NameMaxLength).IsRequired();
        builder.Property(l => l.Area).HasMaxLength(SiteLocation.NameMaxLength).IsRequired();
        builder.Property(l => l.AreaAr).HasMaxLength(SiteLocation.NameMaxLength).IsRequired();
        builder.Property(l => l.Status).HasConversion<byte>().IsRequired();
        builder.Property(l => l.Hours).HasMaxLength(SiteLocation.HoursMaxLength);
        builder.Property(l => l.HoursAr).HasMaxLength(SiteLocation.HoursMaxLength);
        builder.Property(l => l.MapX).HasPrecision(5, 2);
        builder.Property(l => l.MapY).HasPrecision(5, 2);
        builder.Property(l => l.Latitude).HasPrecision(9, 6);
        builder.Property(l => l.Longitude).HasPrecision(9, 6);
        builder.Property(l => l.MapUrl).HasMaxLength(SiteLocation.MapUrlMaxLength);
        builder.Property(l => l.IsPublished).HasDefaultValue(true).IsRequired();

        builder.HasOne<SiteGovernorate>()
            .WithMany()
            .HasForeignKey(l => l.GovernorateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(l => l.SortOrder).HasDatabaseName("ix_locations_sort_order");
    }
}

/// <summary>Maps <see cref="SiteSettings"/> to <c>site.settings</c>.</summary>
/// <remarks>Layer: Persistence.</remarks>
public sealed class SiteSettingsConfiguration : IEntityTypeConfiguration<SiteSettings>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SiteSettings> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("settings", SiteSchema.Name);
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.PhoneE164).HasMaxLength(SiteSettings.PhoneMaxLength).IsUnicode(false).IsRequired();
        builder.Property(s => s.PhoneDisplay).HasMaxLength(SiteSettings.PhoneDisplayMaxLength).IsRequired();
        builder.Property(s => s.PhoneDisplayIntl).HasMaxLength(SiteSettings.PhoneDisplayMaxLength).IsRequired();
        builder.Property(s => s.Email).HasMaxLength(SiteSettings.EmailMaxLength).IsRequired();
        builder.Property(s => s.FacebookUrl).HasMaxLength(SiteSettings.UrlMaxLength).IsRequired();
        builder.Property(s => s.MetaTitle).HasMaxLength(SiteSettings.MetaTitleMaxLength).IsRequired();
        builder.Property(s => s.MetaTitleAr).HasMaxLength(SiteSettings.MetaTitleMaxLength).IsRequired();
        builder.Property(s => s.MetaDescription).HasMaxLength(SiteSettings.MetaDescriptionMaxLength).IsRequired();
        builder.Property(s => s.MetaDescriptionAr).HasMaxLength(SiteSettings.MetaDescriptionMaxLength).IsRequired();
    }
}

/// <summary>Maps <see cref="SiteImage"/> to <c>site.images</c>.</summary>
/// <remarks>Layer: Persistence. A picture in use cannot be deleted.</remarks>
public sealed class SiteImageConfiguration : IEntityTypeConfiguration<SiteImage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SiteImage> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("images", SiteSchema.Name);
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.Slot).HasMaxLength(SiteImage.SlotMaxLength).IsUnicode(false).IsRequired();

        builder.HasOne<SiteMedia>()
            .WithMany()
            .HasForeignKey(i => i.MediaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => i.Slot).IsUnique().HasDatabaseName("ix_images_slot");
    }
}

/// <summary>Shared formatting for check constraints.</summary>
internal static class SiteConstraintText
{
    /// <summary>Formats an integer for SQL.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Its invariant text.</returns>
    public static string Sql(int value) => value.ToString(CultureInfo.InvariantCulture);
}
