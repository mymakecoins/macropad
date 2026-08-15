using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace MacroPad.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MacroPadDbContext))]
[Migration("20260815000000_AddAuditLogsTable")]
public partial class AddAuditLogsTable : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "audit_logs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Timestamp = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                Category = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                Action = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                Detail = table.Column<string>(type: "TEXT", maxLength: 2048, nullable: false),
                DeviceId = table.Column<Guid>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_audit_logs", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_audit_logs_Timestamp",
            table: "audit_logs",
            column: "Timestamp");

        migrationBuilder.CreateIndex(
            name: "IX_audit_logs_Category",
            table: "audit_logs",
            column: "Category");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "audit_logs");
    }
}
