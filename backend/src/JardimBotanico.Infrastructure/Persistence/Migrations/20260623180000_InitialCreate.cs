using System;
using JardimBotanico.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JardimBotanico.Infrastructure.Persistence.Migrations;

[DbContext(typeof(JardimDbContext))]
[Migration("20260623180000_InitialCreate")]
public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(name: "jardim");

        migrationBuilder.CreateTable(
            name: "bookings",
            schema: "jardim",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                protocol = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                visitor_name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                visitor_email = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                visitor_phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                visitor_city = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                visit_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                visit_date = table.Column<DateOnly>(type: "date", nullable: false),
                start_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                people = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                checked_in_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                cancelled_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_bookings", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_bookings_slot",
            schema: "jardim",
            table: "bookings",
            columns: new[] { "visit_type", "visit_date", "start_time" });

        migrationBuilder.CreateIndex(
            name: "ix_bookings_status",
            schema: "jardim",
            table: "bookings",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "ux_bookings_protocol",
            schema: "jardim",
            table: "bookings",
            column: "protocol",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "bookings",
            schema: "jardim");
    }
}
