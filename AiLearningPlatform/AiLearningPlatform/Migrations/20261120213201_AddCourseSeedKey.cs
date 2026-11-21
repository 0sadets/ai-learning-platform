using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiLearningPlatform.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseSeedKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SeedKey",
                table: "Courses",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Courses_SeedKey",
                table: "Courses",
                column: "SeedKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Courses_SeedKey",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "SeedKey",
                table: "Courses");
        }
    }
}
