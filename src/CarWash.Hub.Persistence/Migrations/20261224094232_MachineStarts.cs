using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarWash.Hub.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MachineStarts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "started_from_web",
                table: "service_usages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "remote_start_enabled",
                table: "machines",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "last_command_revision",
                table: "machine_device_settings",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateTable(
                name: "machine_start_commands",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    machine_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_code = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    revision = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<byte>(type: "tinyint", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    sent_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    answer = table.Column<byte>(type: "tinyint", nullable: false),
                    answered_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    answer_message_id = table.Column<long>(type: "bigint", nullable: true),
                    duration_seconds = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("pk_machine_start_commands", x => x.id);
                    table.CheckConstraint("ck_machine_start_commands_duration_seconds", "duration_seconds IS NULL OR duration_seconds > 0");
                    table.CheckConstraint("ck_machine_start_commands_revision", "revision BETWEEN 0 AND 4294967295");
                    table.ForeignKey(
                        name: "fk_machine_start_commands_machines_machine_id",
                        column: x => x.machine_id,
                        principalTable: "machines",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_machine_start_commands_service_definitions_service_code",
                        column: x => x.service_code,
                        principalTable: "service_definitions",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_machine_device_settings_last_command_revision",
                table: "machine_device_settings",
                sql: "last_command_revision BETWEEN 0 AND 4294967295");

            migrationBuilder.CreateIndex(
                name: "ix_machine_start_commands_machine_id_created_at",
                table: "machine_start_commands",
                columns: new[] { "machine_id", "created_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_machine_start_commands_machine_id_open",
                table: "machine_start_commands",
                column: "machine_id",
                unique: true,
                filter: "[status] IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "ix_machine_start_commands_machine_id_revision",
                table: "machine_start_commands",
                columns: new[] { "machine_id", "revision" },
                unique: true,
                filter: "[revision] > 0");

            migrationBuilder.CreateIndex(
                name: "ix_machine_start_commands_service_code",
                table: "machine_start_commands",
                column: "service_code");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "machine_start_commands");

            migrationBuilder.DropCheckConstraint(
                name: "ck_machine_device_settings_last_command_revision",
                table: "machine_device_settings");

            migrationBuilder.DropColumn(
                name: "started_from_web",
                table: "service_usages");

            migrationBuilder.DropColumn(
                name: "remote_start_enabled",
                table: "machines");

            migrationBuilder.DropColumn(
                name: "last_command_revision",
                table: "machine_device_settings");
        }
    }
}
