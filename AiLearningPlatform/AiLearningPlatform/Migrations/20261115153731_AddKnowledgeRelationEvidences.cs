using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AiLearningPlatform.Migrations
{
    /// <inheritdoc />
    public partial class AddKnowledgeRelationEvidences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KnowledgeRelationEvidences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    KnowledgeRelationId = table.Column<int>(type: "integer", nullable: false),
                    CourseMaterialId = table.Column<int>(type: "integer", nullable: false),
                    ChunkIndex = table.Column<int>(type: "integer", nullable: false),
                    Excerpt = table.Column<string>(type: "character varying(2500)", maxLength: 2500, nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeRelationEvidences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KnowledgeRelationEvidences_CourseMaterials_CourseMaterialId",
                        column: x => x.CourseMaterialId,
                        principalTable: "CourseMaterials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KnowledgeRelationEvidences_KnowledgeRelations_KnowledgeRela~",
                        column: x => x.KnowledgeRelationId,
                        principalTable: "KnowledgeRelations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeRelationEvidences_CourseMaterialId",
                table: "KnowledgeRelationEvidences",
                column: "CourseMaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeRelationEvidences_KnowledgeRelationId_CourseMateri~",
                table: "KnowledgeRelationEvidences",
                columns: new[] { "KnowledgeRelationId", "CourseMaterialId", "ChunkIndex", "Role" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KnowledgeRelationEvidences");
        }
    }
}
