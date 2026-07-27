using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PeregriNation.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class UpdateEntitiesV3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Flags_CountryId",
                table: "Flags");

            migrationBuilder.CreateIndex(
                name: "IX_Flags_CountryId",
                table: "Flags",
                column: "CountryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Flags_CountryId",
                table: "Flags");

            migrationBuilder.CreateIndex(
                name: "IX_Flags_CountryId",
                table: "Flags",
                column: "CountryId",
                unique: true);
        }
    }
}
