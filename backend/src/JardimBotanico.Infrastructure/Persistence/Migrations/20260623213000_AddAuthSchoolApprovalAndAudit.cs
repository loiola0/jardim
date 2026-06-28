using System;
using JardimBotanico.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JardimBotanico.Infrastructure.Persistence.Migrations;

[DbContext(typeof(JardimDbContext))]
[Migration("20260623213000_AddAuthSchoolApprovalAndAudit")]
public partial class AddAuthSchoolApprovalAndAudit : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "approval_status",
            schema: "jardim",
            table: "bookings",
            type: "character varying(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "NotRequired");

        migrationBuilder.AddColumn<DateTime>(
            name: "approved_at_utc",
            schema: "jardim",
            table: "bookings",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "approved_by_user_id",
            schema: "jardim",
            table: "bookings",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "rejected_at_utc",
            schema: "jardim",
            table: "bookings",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "rejected_by_user_id",
            schema: "jardim",
            table: "bookings",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "rejection_reason",
            schema: "jardim",
            table: "bookings",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "school_responsible_name",
            schema: "jardim",
            table: "bookings",
            type: "character varying(160)",
            maxLength: 160,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "students_count",
            schema: "jardim",
            table: "bookings",
            type: "integer",
            nullable: true);

        migrationBuilder.Sql("""
            UPDATE jardim.bookings
            SET approval_status = CASE
                WHEN visit_type = 'Escolar' AND status = 'Confirmed' THEN 'Approved'
                WHEN visit_type = 'Escolar' AND status = 'Completed' THEN 'Approved'
                WHEN visit_type = 'Escolar' AND status = 'Cancelled' THEN 'Rejected'
                ELSE 'NotRequired'
            END,
            students_count = CASE WHEN visit_type = 'Escolar' THEN people ELSE NULL END
            """);

        migrationBuilder.CreateTable(
            name: "users",
            schema: "jardim",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                email = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                normalized_email = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                display_name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                role = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                password_hash = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                must_change_password = table.Column<bool>(type: "boolean", nullable: false),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                last_login_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_users", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "audit_logs",
            schema: "jardim",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                action = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                actor_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                actor_email = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: true),
                actor_role = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                entity_type = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                entity_id = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                metadata_json = table.Column<string>(type: "jsonb", nullable: true),
                ip_address = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                user_agent = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_audit_logs", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "refresh_tokens",
            schema: "jardim",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                revoked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by_ip = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                revoked_by_ip = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                replaced_by_token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_refresh_tokens", x => x.id);
                table.ForeignKey(
                    name: "fk_refresh_tokens_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "jardim",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_bookings_approval_status",
            schema: "jardim",
            table: "bookings",
            column: "approval_status");

        migrationBuilder.CreateIndex(
            name: "ix_audit_logs_action",
            schema: "jardim",
            table: "audit_logs",
            column: "action");

        migrationBuilder.CreateIndex(
            name: "ix_audit_logs_created_at",
            schema: "jardim",
            table: "audit_logs",
            column: "created_at_utc");

        migrationBuilder.CreateIndex(
            name: "ux_refresh_tokens_hash",
            schema: "jardim",
            table: "refresh_tokens",
            column: "token_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_refresh_tokens_user_id",
            schema: "jardim",
            table: "refresh_tokens",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ux_users_normalized_email",
            schema: "jardim",
            table: "users",
            column: "normalized_email",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "audit_logs", schema: "jardim");
        migrationBuilder.DropTable(name: "refresh_tokens", schema: "jardim");
        migrationBuilder.DropTable(name: "users", schema: "jardim");

        migrationBuilder.DropIndex(
            name: "ix_bookings_approval_status",
            schema: "jardim",
            table: "bookings");

        migrationBuilder.DropColumn(name: "approval_status", schema: "jardim", table: "bookings");
        migrationBuilder.DropColumn(name: "approved_at_utc", schema: "jardim", table: "bookings");
        migrationBuilder.DropColumn(name: "approved_by_user_id", schema: "jardim", table: "bookings");
        migrationBuilder.DropColumn(name: "rejected_at_utc", schema: "jardim", table: "bookings");
        migrationBuilder.DropColumn(name: "rejected_by_user_id", schema: "jardim", table: "bookings");
        migrationBuilder.DropColumn(name: "rejection_reason", schema: "jardim", table: "bookings");
        migrationBuilder.DropColumn(name: "school_responsible_name", schema: "jardim", table: "bookings");
        migrationBuilder.DropColumn(name: "students_count", schema: "jardim", table: "bookings");
    }
}
