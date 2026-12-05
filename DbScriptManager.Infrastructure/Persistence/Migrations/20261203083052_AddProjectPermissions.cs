using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DbScriptManager.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProjectPermissions",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CanCreate = table.Column<bool>(type: "bit", nullable: false),
                    CanRead = table.Column<bool>(type: "bit", nullable: false),
                    CanUpdate = table.Column<bool>(type: "bit", nullable: false),
                    CanDelete = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    Created = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Modified = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectPermissions", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ProjectPermissions_Projects_ProjectID",
                        column: x => x.ProjectID,
                        principalTable: "Projects",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectPermissions_Users_UserID",
                        column: x => x.UserID,
                        principalTable: "Users",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectPermissions_ProjectID",
                table: "ProjectPermissions",
                column: "ProjectID");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectPermissions_UserID_ProjectID",
                table: "ProjectPermissions",
                columns: new[] { "UserID", "ProjectID" },
                unique: true);

            // Before this migration every user could work in every project. Keep it that way for existing
            // users and projects, so nobody loses access at upgrade; Admins narrow it down per user afterwards.
            migrationBuilder.Sql("""
                INSERT INTO ProjectPermissions
                    (ID, UserID, ProjectID, CanCreate, CanRead, CanUpdate, CanDelete, IsDeleted, Created, CreatedBy, Modified, ModifiedBy)
                SELECT NEWID(), u.ID, p.ID, 1, 1, 1, 1, 0, SYSUTCDATETIME(), 'system', SYSUTCDATETIME(), 'system'
                FROM Users u
                CROSS JOIN Projects p
                WHERE p.IsDeleted = 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProjectPermissions");
        }
    }
}
