using JardimBotanico.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JardimBotanico.Infrastructure.Persistence.Migrations;

[DbContext(typeof(JardimDbContext))]
[Migration("20260623223000_AddBookingRequesterIp")]
public partial class AddBookingRequesterIp : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "requester_ip_address",
            schema: "jardim",
            table: "bookings",
            type: "character varying(80)",
            maxLength: 80,
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "requester_ip_address",
            schema: "jardim",
            table: "bookings");
    }
}
