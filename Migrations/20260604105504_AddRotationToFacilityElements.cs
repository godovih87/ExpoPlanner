using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpoPlanner.Migrations
{
    /// <inheritdoc />
    public partial class AddRotationToFacilityElements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Rotation",
                table: "FacilityElements",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Rotation",
                table: "FacilityElements");
        }
    }
}
