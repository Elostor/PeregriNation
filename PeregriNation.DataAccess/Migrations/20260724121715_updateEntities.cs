using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PeregriNation.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class updateEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Category",
                table: "Attractions",
                newName: "XId");

            migrationBuilder.AddColumn<string>(
                name: "LatLng",
                table: "Countries",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "GeonameId",
                table: "Cities",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Population",
                table: "Cities",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kinds",
                table: "Attractions",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Point",
                table: "Attractions",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Rate",
                table: "Attractions",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LatLng",
                table: "Countries");

            migrationBuilder.DropColumn(
                name: "Population",
                table: "Cities");

            migrationBuilder.DropColumn(
                name: "Kinds",
                table: "Attractions");

            migrationBuilder.DropColumn(
                name: "Point",
                table: "Attractions");

            migrationBuilder.DropColumn(
                name: "Rate",
                table: "Attractions");

            migrationBuilder.RenameColumn(
                name: "XId",
                table: "Attractions",
                newName: "Category");

            migrationBuilder.AlterColumn<string>(
                name: "GeonameId",
                table: "Cities",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);
        }
    }
}
