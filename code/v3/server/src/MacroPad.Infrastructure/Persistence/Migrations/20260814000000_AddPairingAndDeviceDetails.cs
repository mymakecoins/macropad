using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace MacroPad.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MacroPadDbContext))]
[Migration("20260814000000_AddPairingAndDeviceDetails")]
public partial class AddPairingAndDeviceDetails : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Name",
            table: "devices",
            type: "TEXT",
            maxLength: 80,
            nullable: false,
            defaultValue: "Device");

        migrationBuilder.AddColumn<Guid>(
            name: "InstallationId",
            table: "devices",
            type: "TEXT",
            nullable: false,
            defaultValue: Guid.Empty);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "CreatedAt",
            table: "devices",
            type: "TEXT",
            nullable: false,
            defaultValue: DateTimeOffset.UtcNow);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "LastSeenAt",
            table: "devices",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "RevokedAt",
            table: "devices",
            type: "TEXT",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_devices_InstallationId",
            table: "devices",
            column: "InstallationId");

        migrationBuilder.CreateTable(
            name: "pairing_sessions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Pin = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                SecretHash = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                CertificateFingerprint = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                ConsumedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_pairing_sessions", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_pairing_sessions_Pin",
            table: "pairing_sessions",
            column: "Pin");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("pairing_sessions");
        migrationBuilder.DropIndex(name: "IX_devices_InstallationId", table: "devices");
        migrationBuilder.DropColumn(name: "Name", table: "devices");
        migrationBuilder.DropColumn(name: "InstallationId", table: "devices");
        migrationBuilder.DropColumn(name: "CreatedAt", table: "devices");
        migrationBuilder.DropColumn(name: "LastSeenAt", table: "devices");
        migrationBuilder.DropColumn(name: "RevokedAt", table: "devices");
    }
}
