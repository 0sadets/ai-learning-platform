using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AiLearningPlatform.Migrations
{
    /// <inheritdoc />
    public partial class AddKnowledgeTopics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KnowledgeTopics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CourseKnowledgeGraphId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1500)", maxLength: 1500, nullable: true),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    LastSeenRevision = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeTopics", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KnowledgeTopics_CourseKnowledgeGraphs_CourseKnowledgeGraphId",
                        column: x => x.CourseKnowledgeGraphId,
                        principalTable: "CourseKnowledgeGraphs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KnowledgeTopicConcepts",
                columns: table => new
                {
                    KnowledgeTopicId = table.Column<int>(type: "integer", nullable: false),
                    KnowledgeConceptId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeTopicConcepts", x => new { x.KnowledgeTopicId, x.KnowledgeConceptId });
                    table.ForeignKey(
                        name: "FK_KnowledgeTopicConcepts_KnowledgeConcepts_KnowledgeConceptId",
                        column: x => x.KnowledgeConceptId,
                        principalTable: "KnowledgeConcepts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KnowledgeTopicConcepts_KnowledgeTopics_KnowledgeTopicId",
                        column: x => x.KnowledgeTopicId,
                        principalTable: "KnowledgeTopics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeTopicConcepts_KnowledgeConceptId",
                table: "KnowledgeTopicConcepts",
                column: "KnowledgeConceptId");

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeTopics_CourseKnowledgeGraphId_NormalizedName",
                table: "KnowledgeTopics",
                columns: new[] { "CourseKnowledgeGraphId", "NormalizedName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KnowledgeTopicConcepts");

            migrationBuilder.DropTable(
                name: "KnowledgeTopics");
        }
    }
}
