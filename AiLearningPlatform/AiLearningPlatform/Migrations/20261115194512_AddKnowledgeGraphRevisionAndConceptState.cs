using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiLearningPlatform.Migrations
{
    /// <inheritdoc />
    public partial class AddKnowledgeGraphRevisionAndConceptState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "KnowledgeConcepts",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "LastSeenRevision",
                table: "KnowledgeConcepts",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Revision",
                table: "CourseKnowledgeGraphs",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "KnowledgeConcepts");

            migrationBuilder.DropColumn(
                name: "LastSeenRevision",
                table: "KnowledgeConcepts");

            migrationBuilder.DropColumn(
                name: "Revision",
                table: "CourseKnowledgeGraphs");
        }
    }
}
