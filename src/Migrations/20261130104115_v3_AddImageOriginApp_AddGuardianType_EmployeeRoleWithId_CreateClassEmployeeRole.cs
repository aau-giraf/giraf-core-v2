using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace giraf_core_v2.Migrations
{
    /// <inheritdoc />
    public partial class v3_AddImageOriginApp_AddGuardianType_EmployeeRoleWithId_CreateClassEmployeeRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserRole");

            migrationBuilder.AddColumn<string>(
                name: "OriginApp",
                table: "Image",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "GuardianType",
                table: "Guardianship",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "EmployeeRole",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    NonCitizenId = table.Column<int>(type: "integer", nullable: false),
                    OrganizationId = table.Column<int>(type: "integer", nullable: false),
                    Role = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeRole", x => x.Id);
                    table.UniqueConstraint("AK_EmployeeRole_NonCitizenId_Role_OrganizationId", x => new { x.NonCitizenId, x.Role, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_EmployeeRole_NonCitizen_NonCitizenId",
                        column: x => x.NonCitizenId,
                        principalTable: "NonCitizen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EmployeeRole_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ClassEmployeeRole",
                columns: table => new
                {
                    ClassId = table.Column<int>(type: "integer", nullable: false),
                    EmployeeRoleId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassEmployeeRole", x => new { x.ClassId, x.EmployeeRoleId });
                    table.ForeignKey(
                        name: "FK_ClassEmployeeRole_Class_ClassId",
                        column: x => x.ClassId,
                        principalTable: "Class",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClassEmployeeRole_EmployeeRole_EmployeeRoleId",
                        column: x => x.EmployeeRoleId,
                        principalTable: "EmployeeRole",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Image_ClassId",
                table: "Image",
                column: "ClassId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassEmployeeRole_EmployeeRoleId",
                table: "ClassEmployeeRole",
                column: "EmployeeRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeRole_OrganizationId",
                table: "EmployeeRole",
                column: "OrganizationId");

            migrationBuilder.AddForeignKey(
                name: "FK_Image_Class_ClassId",
                table: "Image",
                column: "ClassId",
                principalTable: "Class",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Image_Class_ClassId",
                table: "Image");

            migrationBuilder.DropTable(
                name: "ClassEmployeeRole");

            migrationBuilder.DropTable(
                name: "EmployeeRole");

            migrationBuilder.DropIndex(
                name: "IX_Image_ClassId",
                table: "Image");

            migrationBuilder.DropColumn(
                name: "OriginApp",
                table: "Image");

            migrationBuilder.DropColumn(
                name: "GuardianType",
                table: "Guardianship");

            migrationBuilder.CreateTable(
                name: "UserRole",
                columns: table => new
                {
                    NonCitizenId = table.Column<int>(type: "integer", nullable: false),
                    Role = table.Column<string>(type: "text", nullable: false),
                    OrganizationId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRole", x => new { x.NonCitizenId, x.Role, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_UserRole_NonCitizen_NonCitizenId",
                        column: x => x.NonCitizenId,
                        principalTable: "NonCitizen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserRole_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserRole_OrganizationId",
                table: "UserRole",
                column: "OrganizationId");
        }
    }
}