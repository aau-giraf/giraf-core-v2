using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace giraf_core_v2.Migrations
{
    /// <inheritdoc />
    public partial class ConfigureDeleteActions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Citizen_Class_ClassId",
                table: "Citizen");

            migrationBuilder.DropForeignKey(
                name: "FK_Guardianship_NonCitizen_GuardianId",
                table: "Guardianship");

            migrationBuilder.DropForeignKey(
                name: "FK_Image_Citizen_CitizenId",
                table: "Image");

            migrationBuilder.DropForeignKey(
                name: "FK_Image_Class_ClassId",
                table: "Image");

            migrationBuilder.DropForeignKey(
                name: "FK_Image_Organization_OrganizationId",
                table: "Image");

            migrationBuilder.AddForeignKey(
                name: "FK_Citizen_Class_ClassId",
                table: "Citizen",
                column: "ClassId",
                principalTable: "Class",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Guardianship_NonCitizen_GuardianId",
                table: "Guardianship",
                column: "GuardianId",
                principalTable: "NonCitizen",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Image_Citizen_CitizenId",
                table: "Image",
                column: "CitizenId",
                principalTable: "Citizen",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Image_Class_ClassId",
                table: "Image",
                column: "ClassId",
                principalTable: "Class",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Image_Organization_OrganizationId",
                table: "Image",
                column: "OrganizationId",
                principalTable: "Organization",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Citizen_Class_ClassId",
                table: "Citizen");

            migrationBuilder.DropForeignKey(
                name: "FK_Guardianship_NonCitizen_GuardianId",
                table: "Guardianship");

            migrationBuilder.DropForeignKey(
                name: "FK_Image_Citizen_CitizenId",
                table: "Image");

            migrationBuilder.DropForeignKey(
                name: "FK_Image_Class_ClassId",
                table: "Image");

            migrationBuilder.DropForeignKey(
                name: "FK_Image_Organization_OrganizationId",
                table: "Image");

            migrationBuilder.AddForeignKey(
                name: "FK_Citizen_Class_ClassId",
                table: "Citizen",
                column: "ClassId",
                principalTable: "Class",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Guardianship_NonCitizen_GuardianId",
                table: "Guardianship",
                column: "GuardianId",
                principalTable: "NonCitizen",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Image_Citizen_CitizenId",
                table: "Image",
                column: "CitizenId",
                principalTable: "Citizen",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Image_Class_ClassId",
                table: "Image",
                column: "ClassId",
                principalTable: "Class",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Image_Organization_OrganizationId",
                table: "Image",
                column: "OrganizationId",
                principalTable: "Organization",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
