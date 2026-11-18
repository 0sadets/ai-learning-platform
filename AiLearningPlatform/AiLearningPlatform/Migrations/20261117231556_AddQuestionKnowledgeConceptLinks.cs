using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiLearningPlatform.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionKnowledgeConceptLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QuestionKnowledgeConcepts",
                columns: table => new
                {
                    QuestionId = table.Column<int>(type: "integer", nullable: false),
                    KnowledgeConceptId = table.Column<int>(type: "integer", nullable: false),
                    Source = table.Column<int>(type: "integer", nullable: false),
                    IsConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionKnowledgeConcepts", x => new { x.QuestionId, x.KnowledgeConceptId });
                    table.ForeignKey(
                        name: "FK_QuestionKnowledgeConcepts_KnowledgeConcepts_KnowledgeConcep~",
                        column: x => x.KnowledgeConceptId,
                        principalTable: "KnowledgeConcepts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QuestionKnowledgeConcepts_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuestionKnowledgeConcepts_KnowledgeConceptId",
                table: "QuestionKnowledgeConcepts",
                column: "KnowledgeConceptId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuestionKnowledgeConcepts");
        }
    }
}
