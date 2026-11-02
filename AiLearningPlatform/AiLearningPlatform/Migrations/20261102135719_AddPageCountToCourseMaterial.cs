using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiLearningPlatform.Migrations
{
    /// <inheritdoc />
    public partial class AddPageCountToCourseMaterial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PageCount",
                table: "CourseMaterials",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PageCount",
                table: "CourseMaterials");
        }
    }
}
