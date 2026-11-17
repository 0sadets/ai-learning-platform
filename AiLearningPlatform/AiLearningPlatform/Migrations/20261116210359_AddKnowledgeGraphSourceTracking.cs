using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiLearningPlatform.Migrations
{
    /// <inheritdoc />
    public partial class AddKnowledgeGraphSourceTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SourceContentHash",
                table: "CourseKnowledgeGraphs",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceMaterialIdsJson",
                table: "CourseKnowledgeGraphs",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SourceContentHash",
                table: "CourseKnowledgeGraphs");

            migrationBuilder.DropColumn(
                name: "SourceMaterialIdsJson",
                table: "CourseKnowledgeGraphs");
        }
    }
}
