using CarWash.Hub.Domain.Entities.Site;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Hub.Persistence.Configurations.Site;

/// <summary>Maps <see cref="SiteMedia"/> to <c>site.media</c>.</summary>
/// <remarks>Layer: Persistence. The same bytes are stored once: the SHA-256 is unique.</remarks>
public sealed class SiteMediaConfiguration : IEntityTypeConfiguration<SiteMedia>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SiteMedia> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("media", SiteSchema.Name, table =>
        {
            table.HasCheckConstraint("ck_media_content_type", "content_type IN ('image/png', 'image/jpeg', 'image/webp')");
            table.HasCheckConstraint("ck_media_length", $"length BETWEEN 1 AND {SiteConstraintText.Sql(SiteMedia.MaxBytes)}");
        });
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Sha256).HasMaxLength(32).IsFixedLength().IsRequired();
        builder.Property(m => m.ContentType).HasMaxLength(SiteMedia.ContentTypeMaxLength).IsUnicode(false).IsRequired();
        builder.Property(m => m.FileName).HasMaxLength(SiteMedia.FileNameMaxLength);
        builder.Property(m => m.Data).HasColumnType("varbinary(max)").IsRequired();
        builder.HasIndex(m => m.Sha256).IsUnique().HasDatabaseName("ix_media_sha256");
    }
}

/// <summary>Maps <see cref="SitePublication"/> to <c>site.publications</c>.</summary>
/// <remarks>Layer: Persistence. Two admins publishing at once collide on the unique version.</remarks>
public sealed class SitePublicationConfiguration : IEntityTypeConfiguration<SitePublication>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SitePublication> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("publications", SiteSchema.Name, table => table.HasCheckConstraint("ck_publications_version", "version > 0"));
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).UseIdentityColumn();
        builder.Property(p => p.ContentJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(p => p.ContentHash).HasMaxLength(32).IsFixedLength().IsRequired();
        builder.Property(p => p.Note).HasMaxLength(SitePublication.NoteMaxLength);
        builder.HasIndex(p => p.Version).IsUnique().HasDatabaseName("ix_publications_version");
    }
}

/// <summary>Maps <see cref="SitePreviewToken"/> to <c>site.preview_tokens</c>.</summary>
/// <remarks>Layer: Persistence.</remarks>
public sealed class SitePreviewTokenConfiguration : IEntityTypeConfiguration<SitePreviewToken>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SitePreviewToken> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("preview_tokens", SiteSchema.Name);
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).UseIdentityColumn();
        builder.Property(t => t.TokenHash).HasMaxLength(32).IsFixedLength().IsRequired();
        builder.HasIndex(t => t.TokenHash).IsUnique().HasDatabaseName("ix_preview_tokens_token_hash");
        builder.HasIndex(t => t.ExpiresAt).HasDatabaseName("ix_preview_tokens_expires_at");
    }
}
