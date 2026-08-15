using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace MacroPad.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MacroPadDbContext))]
[Migration("20260812000000_InitialCreate")]
public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("configurations", t => new { Id = t.Column<Guid>(nullable: false), Version = t.Column<long>(nullable: false), PageCount = t.Column<int>(nullable: false), UpdatedAt = t.Column<DateTimeOffset>(nullable: false) }, constraints: t => { t.PrimaryKey("PK_configurations", x => x.Id); t.CheckConstraint("CK_configurations_page_count", "PageCount BETWEEN 1 AND 32"); });
        migrationBuilder.CreateTable("devices", t => new { Id = t.Column<Guid>(nullable: false), TokenHash = t.Column<string>(maxLength: 256, nullable: false) }, constraints: t => t.PrimaryKey("PK_devices", x => x.Id));
        migrationBuilder.CreateTable("pages", t => new { Id = t.Column<Guid>(nullable: false), ConfigurationId = t.Column<Guid>(nullable: false), Position = t.Column<int>(nullable: false) }, constraints: t => { t.PrimaryKey("PK_pages", x => x.Id); t.ForeignKey("FK_pages_configurations_ConfigurationId", x => x.ConfigurationId, "configurations", "Id", onDelete: ReferentialAction.Cascade); t.CheckConstraint("CK_pages_position", "Position BETWEEN 1 AND 32"); });
        migrationBuilder.CreateTable("executions", t => new { Id = t.Column<Guid>(nullable: false), DeviceId = t.Column<Guid>(nullable: false), RequestId = t.Column<Guid>(nullable: false), MacroId = t.Column<Guid>(nullable: false), Status = t.Column<int>(nullable: false), AcceptedAt = t.Column<DateTimeOffset>(nullable: false), StartedAt = t.Column<DateTimeOffset>(nullable: true), CompletedAt = t.Column<DateTimeOffset>(nullable: true), ErrorCode = t.Column<string>(nullable: true), DurationTicks = t.Column<long>(nullable: true) }, constraints: t => { t.PrimaryKey("PK_executions", x => x.Id); t.ForeignKey("FK_executions_configurations_MacroId", x => x.MacroId, "configurations", "Id", onDelete: ReferentialAction.Restrict); });
        migrationBuilder.CreateTable("buttons", t => new { Id = t.Column<Guid>(nullable: false), PageId = t.Column<Guid>(nullable: false), Position = t.Column<int>(nullable: false) }, constraints: t => { t.PrimaryKey("PK_buttons", x => x.Id); t.ForeignKey("FK_buttons_pages_PageId", x => x.PageId, "pages", "Id", onDelete: ReferentialAction.Cascade); t.CheckConstraint("CK_buttons_position", "Position BETWEEN 1 AND 32"); });
        migrationBuilder.CreateTable("actions", t => new { Id = t.Column<Guid>(nullable: false), ButtonId = t.Column<Guid>(nullable: false), Position = t.Column<int>(nullable: false), Type = t.Column<string>(maxLength: 64, nullable: false) }, constraints: t => { t.PrimaryKey("PK_actions", x => x.Id); t.ForeignKey("FK_actions_buttons_ButtonId", x => x.ButtonId, "buttons", "Id", onDelete: ReferentialAction.Cascade); t.CheckConstraint("CK_actions_position", "Position BETWEEN 1 AND 8"); });
        migrationBuilder.CreateIndex(name: "IX_devices_TokenHash", table: "devices", column: "TokenHash", unique: true);
        migrationBuilder.CreateIndex(name: "IX_pages_ConfigurationId_Position", table: "pages", columns: ["ConfigurationId", "Position"], unique: true);
        migrationBuilder.CreateIndex(name: "IX_buttons_PageId_Position", table: "buttons", columns: ["PageId", "Position"], unique: true);
        migrationBuilder.CreateIndex(name: "IX_actions_ButtonId_Position", table: "actions", columns: ["ButtonId", "Position"], unique: true);
        migrationBuilder.CreateIndex(name: "IX_executions_DeviceId_RequestId", table: "executions", columns: ["DeviceId", "RequestId"], unique: true);
        migrationBuilder.CreateIndex(name: "IX_executions_MacroId", table: "executions", column: "MacroId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("actions"); migrationBuilder.DropTable("buttons"); migrationBuilder.DropTable("executions"); migrationBuilder.DropTable("pages"); migrationBuilder.DropTable("devices"); migrationBuilder.DropTable("configurations");
    }
}
