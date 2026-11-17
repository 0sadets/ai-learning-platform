using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AiLearningPlatform.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseKnowledgeGraph : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CourseKnowledgeGraphs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CourseId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseKnowledgeGraphs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseKnowledgeGraphs_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KnowledgeConcepts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CourseKnowledgeGraphId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1500)", maxLength: 1500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeConcepts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KnowledgeConcepts_CourseKnowledgeGraphs_CourseKnowledgeGrap~",
                        column: x => x.CourseKnowledgeGraphId,
                        principalTable: "CourseKnowledgeGraphs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KnowledgeConceptEvidences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    KnowledgeConceptId = table.Column<int>(type: "integer", nullable: false),
                    CourseMaterialId = table.Column<int>(type: "integer", nullable: false),
                    ChunkIndex = table.Column<int>(type: "integer", nullable: false),
                    Excerpt = table.Column<string>(type: "character varying(2500)", maxLength: 2500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeConceptEvidences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KnowledgeConceptEvidences_CourseMaterials_CourseMaterialId",
                        column: x => x.CourseMaterialId,
                        principalTable: "CourseMaterials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KnowledgeConceptEvidences_KnowledgeConcepts_KnowledgeConcep~",
                        column: x => x.KnowledgeConceptId,
                        principalTable: "KnowledgeConcepts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KnowledgeRelations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SourceConceptId = table.Column<int>(type: "integer", nullable: false),
                    TargetConceptId = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    SourceMaterialId = table.Column<int>(type: "integer", nullable: true),
                    SourceChunkIndex = table.Column<int>(type: "integer", nullable: true),
                    EvidenceExcerpt = table.Column<string>(type: "character varying(2500)", maxLength: 2500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeRelations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KnowledgeRelations_CourseMaterials_SourceMaterialId",
                        column: x => x.SourceMaterialId,
                        principalTable: "CourseMaterials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_KnowledgeRelations_KnowledgeConcepts_SourceConceptId",
                        column: x => x.SourceConceptId,
                        principalTable: "KnowledgeConcepts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KnowledgeRelations_KnowledgeConcepts_TargetConceptId",
                        column: x => x.TargetConceptId,
                        principalTable: "KnowledgeConcepts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseKnowledgeGraphs_CourseId",
                table: "CourseKnowledgeGraphs",
                column: "CourseId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeConceptEvidences_CourseMaterialId",
                table: "KnowledgeConceptEvidences",
                column: "CourseMaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeConceptEvidences_KnowledgeConceptId_CourseMaterial~",
                table: "KnowledgeConceptEvidences",
                columns: new[] { "KnowledgeConceptId", "CourseMaterialId", "ChunkIndex" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeConcepts_CourseKnowledgeGraphId_NormalizedName",
                table: "KnowledgeConcepts",
                columns: new[] { "CourseKnowledgeGraphId", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeRelations_SourceConceptId_TargetConceptId_Type",
                table: "KnowledgeRelations",
                columns: new[] { "SourceConceptId", "TargetConceptId", "Type" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeRelations_SourceMaterialId",
                table: "KnowledgeRelations",
                column: "SourceMaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeRelations_TargetConceptId",
                table: "KnowledgeRelations",
                column: "TargetConceptId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KnowledgeConceptEvidences");

            migrationBuilder.DropTable(
                name: "KnowledgeRelations");

            migrationBuilder.DropTable(
                name: "KnowledgeConcepts");

            migrationBuilder.DropTable(
                name: "CourseKnowledgeGraphs");
        }
    }
}
