using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarWash.Hub.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SiteCms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "site");

            migrationBuilder.CreateTable(
                name: "contact_requests",
                schema: "site",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    phone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    phone_digits = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    topic_text = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    message = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    language = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                    ip_address = table.Column<string>(type: "varchar(45)", unicode: false, maxLength: 45, nullable: false),
                    user_agent = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    status = table.Column<byte>(type: "tinyint", nullable: false),
                    admin_note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    handled_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    handled_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    email_sent_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_contact_requests", x => x.id);
                    table.CheckConstraint("ck_contact_requests_status", "status IN (1, 2, 3, 4, 5)");
                });

            migrationBuilder.CreateTable(
                name: "governorates",
                schema: "site",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    slug = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    map_label_x = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    map_label_y = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    is_visible = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_governorates", x => x.id);
                    table.CheckConstraint("ck_governorates_map_label_x", "map_label_x BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_governorates_map_label_y", "map_label_y BETWEEN 0 AND 100");
                });

            migrationBuilder.CreateTable(
                name: "list_items",
                schema: "site",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    list_key = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    parent_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    title_ar = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    subtitle = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    subtitle_ar = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    detail = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    detail_ar = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    value = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    number = table.Column<decimal>(type: "decimal(9,3)", precision: 9, scale: 3, nullable: true),
                    status = table.Column<byte>(type: "tinyint", nullable: true),
                    flag = table.Column<bool>(type: "bit", nullable: false),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    is_visible = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_list_items", x => x.id);
                    table.CheckConstraint("ck_list_items_status", "status IS NULL OR status IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "fk_list_items_list_items_parent_id",
                        column: x => x.parent_id,
                        principalSchema: "site",
                        principalTable: "list_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "media",
                schema: "site",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    sha256 = table.Column<byte[]>(type: "binary(32)", fixedLength: true, maxLength: 32, nullable: false),
                    content_type = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    width = table.Column<int>(type: "int", nullable: false),
                    height = table.Column<int>(type: "int", nullable: false),
                    length = table.Column<int>(type: "int", nullable: false),
                    file_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    data = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_media", x => x.id);
                    table.CheckConstraint("ck_media_content_type", "content_type IN ('image/png', 'image/jpeg', 'image/webp')");
                    table.CheckConstraint("ck_media_length", "length BETWEEN 1 AND 3145728");
                });

            migrationBuilder.CreateTable(
                name: "preview_tokens",
                schema: "site",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    token_hash = table.Column<byte[]>(type: "binary(32)", fixedLength: true, maxLength: 32, nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_preview_tokens", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "publications",
                schema: "site",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    version = table.Column<int>(type: "int", nullable: false),
                    content_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    content_hash = table.Column<byte[]>(type: "binary(32)", fixedLength: true, maxLength: 32, nullable: false),
                    published_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    published_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    note = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    restored_from_version = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_publications", x => x.id);
                    table.CheckConstraint("ck_publications_version", "version > 0");
                });

            migrationBuilder.CreateTable(
                name: "sections",
                schema: "site",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    key = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    is_visible = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sections", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "settings",
                schema: "site",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    phone_e164 = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    phone_display = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    phone_display_intl = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    facebook_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    meta_title = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    meta_title_ar = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    meta_description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    meta_description_ar = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_settings", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "texts",
                schema: "site",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    key = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    value = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    value_ar = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_texts", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "locations",
                schema: "site",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    governorate_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    area = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    area_ar = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    status = table.Column<byte>(type: "tinyint", nullable: false),
                    hours = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    hours_ar = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    map_x = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    map_y = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    map_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    is_published = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_locations", x => x.id);
                    table.CheckConstraint("ck_locations_latitude", "latitude IS NULL OR latitude BETWEEN -90 AND 90");
                    table.CheckConstraint("ck_locations_longitude", "longitude IS NULL OR longitude BETWEEN -180 AND 180");
                    table.CheckConstraint("ck_locations_map_x", "map_x BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_locations_map_y", "map_y BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_locations_status", "status IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "fk_locations_governorates_governorate_id",
                        column: x => x.governorate_id,
                        principalSchema: "site",
                        principalTable: "governorates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "images",
                schema: "site",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    slot = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    media_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_images", x => x.id);
                    table.ForeignKey(
                        name: "fk_images_site_media_media_id",
                        column: x => x.media_id,
                        principalSchema: "site",
                        principalTable: "media",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_contact_requests_ip_address_created_at",
                schema: "site",
                table: "contact_requests",
                columns: new[] { "ip_address", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_contact_requests_phone_digits_created_at",
                schema: "site",
                table: "contact_requests",
                columns: new[] { "phone_digits", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_contact_requests_status_id",
                schema: "site",
                table: "contact_requests",
                columns: new[] { "status", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_governorates_slug",
                schema: "site",
                table: "governorates",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_images_media_id",
                schema: "site",
                table: "images",
                column: "media_id");

            migrationBuilder.CreateIndex(
                name: "ix_images_slot",
                schema: "site",
                table: "images",
                column: "slot",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_list_items_list_key_sort_order",
                schema: "site",
                table: "list_items",
                columns: new[] { "list_key", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "ix_list_items_parent_id",
                schema: "site",
                table: "list_items",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ix_locations_governorate_id",
                schema: "site",
                table: "locations",
                column: "governorate_id");

            migrationBuilder.CreateIndex(
                name: "ix_locations_sort_order",
                schema: "site",
                table: "locations",
                column: "sort_order");

            migrationBuilder.CreateIndex(
                name: "ix_media_sha256",
                schema: "site",
                table: "media",
                column: "sha256",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_preview_tokens_expires_at",
                schema: "site",
                table: "preview_tokens",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "ix_preview_tokens_token_hash",
                schema: "site",
                table: "preview_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_publications_version",
                schema: "site",
                table: "publications",
                column: "version",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sections_key",
                schema: "site",
                table: "sections",
                column: "key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_texts_key",
                schema: "site",
                table: "texts",
                column: "key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "contact_requests",
                schema: "site");

            migrationBuilder.DropTable(
                name: "images",
                schema: "site");

            migrationBuilder.DropTable(
                name: "list_items",
                schema: "site");

            migrationBuilder.DropTable(
                name: "locations",
                schema: "site");

            migrationBuilder.DropTable(
                name: "preview_tokens",
                schema: "site");

            migrationBuilder.DropTable(
                name: "publications",
                schema: "site");

            migrationBuilder.DropTable(
                name: "sections",
                schema: "site");

            migrationBuilder.DropTable(
                name: "settings",
                schema: "site");

            migrationBuilder.DropTable(
                name: "texts",
                schema: "site");

            migrationBuilder.DropTable(
                name: "media",
                schema: "site");

            migrationBuilder.DropTable(
                name: "governorates",
                schema: "site");
        }
    }
}
