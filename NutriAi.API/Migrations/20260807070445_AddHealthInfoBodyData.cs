using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NutriAI.API.Migrations
{

    public partial class AddHealthInfoBodyData : Migration
    {
  
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "SaltG",
                table: "NutritionEntries",
                type: "REAL",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "SugarG",
                table: "NutritionEntries",
                type: "REAL",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<int>(
                name: "Age",
                table: "HealthInfos",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "HeightCm",
                table: "HealthInfos",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "WeightKg",
                table: "HealthInfos",
                type: "REAL",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SaltG",
                table: "NutritionEntries");

            migrationBuilder.DropColumn(
                name: "SugarG",
                table: "NutritionEntries");

            migrationBuilder.DropColumn(
                name: "Age",
                table: "HealthInfos");

            migrationBuilder.DropColumn(
                name: "HeightCm",
                table: "HealthInfos");

            migrationBuilder.DropColumn(
                name: "WeightKg",
                table: "HealthInfos");
        }
    }
}
