using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DbScriptManager.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHistoryDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RestoredFromRevision",
                table: "ScriptRevisions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EntityName",
                table: "AuditLog",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLog_At",
                table: "AuditLog",
                column: "At");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AuditLog_At",
                table: "AuditLog");

            migrationBuilder.DropColumn(
                name: "RestoredFromRevision",
                table: "ScriptRevisions");

            migrationBuilder.DropColumn(
                name: "EntityName",
                table: "AuditLog");
        }
    }
}
