using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NutriAI.API.Migrations
{
    /// <inheritdoc />
    public partial class AddHealthInfo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HealthInfos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    HasDiabetes = table.Column<bool>(type: "INTEGER", nullable: false),
                    HasHypertension = table.Column<bool>(type: "INTEGER", nullable: false),
                    HasCeliac = table.Column<bool>(type: "INTEGER", nullable: false),
                    HasGlutenSensitivity = table.Column<bool>(type: "INTEGER", nullable: false),
                    HasHashimoto = table.Column<bool>(type: "INTEGER", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HealthInfos", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HealthInfos");
        }
    }
}
