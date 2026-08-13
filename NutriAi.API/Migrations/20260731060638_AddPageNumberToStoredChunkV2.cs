using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NutriAI.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPageNumberToStoredChunkV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int> (
                name: "PageNumber",
                table: "StoredChunks",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PageNumber",
                table: "StoredChunks");
        }
    }
}
