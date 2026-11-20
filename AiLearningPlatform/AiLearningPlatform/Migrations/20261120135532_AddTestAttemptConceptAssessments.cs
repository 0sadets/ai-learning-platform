using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AiLearningPlatform.Migrations
{
    /// <inheritdoc />
    public partial class AddTestAttemptConceptAssessments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "KnowledgeAssessmentsCaptured",
                table: "TestAttempts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "TestAttemptConceptAssessments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TestAttemptId = table.Column<int>(type: "integer", nullable: false),
                    QuestionId = table.Column<int>(type: "integer", nullable: false),
                    KnowledgeConceptId = table.Column<int>(type: "integer", nullable: false),
                    QuestionPoints = table.Column<int>(type: "integer", nullable: false),
                    LinkedConceptsCount = table.Column<int>(type: "integer", nullable: false),
                    IsAnswered = table.Column<bool>(type: "boolean", nullable: false),
                    IsCorrect = table.Column<bool>(type: "boolean", nullable: false),
                    GraphRevision = table.Column<int>(type: "integer", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TestAttemptConceptAssessments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TestAttemptConceptAssessments_TestAttempts_TestAttemptId",
                        column: x => x.TestAttemptId,
                        principalTable: "TestAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TestAttemptConceptAssessments_KnowledgeConceptId_TestAttemp~",
                table: "TestAttemptConceptAssessments",
                columns: new[] { "KnowledgeConceptId", "TestAttemptId" });

            migrationBuilder.CreateIndex(
                name: "IX_TestAttemptConceptAssessments_TestAttemptId_QuestionId_Know~",
                table: "TestAttemptConceptAssessments",
                columns: new[] { "TestAttemptId", "QuestionId", "KnowledgeConceptId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TestAttemptConceptAssessments");

            migrationBuilder.DropColumn(
                name: "KnowledgeAssessmentsCaptured",
                table: "TestAttempts");
        }
    }
}
