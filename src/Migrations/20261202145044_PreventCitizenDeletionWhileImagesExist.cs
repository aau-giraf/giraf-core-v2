using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace giraf_core_v2.Migrations
{
    /// <inheritdoc />
    public partial class PreventCitizenDeletionWhileImagesExist : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Image_Citizen_CitizenId",
                table: "Image");

            migrationBuilder.AddForeignKey(
                name: "FK_Image_Citizen_CitizenId",
                table: "Image",
                column: "CitizenId",
                principalTable: "Citizen",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Image_Citizen_CitizenId",
                table: "Image");

            migrationBuilder.AddForeignKey(
                name: "FK_Image_Citizen_CitizenId",
                table: "Image",
                column: "CitizenId",
                principalTable: "Citizen",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
