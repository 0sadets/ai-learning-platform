using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiLearningPlatform.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionAiSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsAiGenerated",
                table: "Questions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "SourceChunkIndex",
                table: "Questions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceExcerpt",
                table: "Questions",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceMaterialId",
                table: "Questions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceMaterialTitle",
                table: "Questions",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Questions_SourceMaterialId",
                table: "Questions",
                column: "SourceMaterialId");

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_CourseMaterials_SourceMaterialId",
                table: "Questions",
                column: "SourceMaterialId",
                principalTable: "CourseMaterials",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Questions_CourseMaterials_SourceMaterialId",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_Questions_SourceMaterialId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "IsAiGenerated",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "SourceChunkIndex",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "SourceExcerpt",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "SourceMaterialId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "SourceMaterialTitle",
                table: "Questions");
        }
    }
}
