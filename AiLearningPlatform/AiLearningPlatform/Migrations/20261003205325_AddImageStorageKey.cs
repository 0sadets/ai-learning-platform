using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiLearningPlatform.Migrations
{
    /// <inheritdoc />
    public partial class AddImageStorageKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImageStorageKey",
                table: "Courses",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImageStorageKey",
                table: "Courses");
        }
    }
}
