using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Embarance.Migrations
{
    /// <inheritdoc />
    public partial class DocumentAnalysis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "stage",
                schema: "embarance",
                table: "document_processing_jobs",
                type: "integer",
                nullable: false,
                defaultValue: 1); // Jobs before this migration were text extraction jobs.

            migrationBuilder.CreateTable(
                name: "document_analyses",
                schema: "embarance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    claim_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    category = table.Column<int>(type: "integer", nullable: false),
                    category_confidence = table.Column<double>(type: "double precision", nullable: false),
                    classification_method = table.Column<int>(type: "integer", nullable: false),
                    category_needs_review = table.Column<bool>(type: "boolean", nullable: false),
                    needs_review = table.Column<bool>(type: "boolean", nullable: false),
                    model_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    prompt_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_document_analyses", x => x.id);
                    table.ForeignKey(
                        name: "fk_document_analyses_claim_documents_claim_document_id",
                        column: x => x.claim_document_id,
                        principalSchema: "embarance",
                        principalTable: "claim_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_document_analyses_document_versions_document_version_id",
                        column: x => x.document_version_id,
                        principalSchema: "embarance",
                        principalTable: "document_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "extracted_fields",
                schema: "embarance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    document_analysis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    type = table.Column<int>(type: "integer", nullable: false),
                    value = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    normalized_value = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    confidence = table.Column<double>(type: "double precision", nullable: false),
                    page_number = table.Column<int>(type: "integer", nullable: false),
                    source_text = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    method = table.Column<int>(type: "integer", nullable: false),
                    is_sensitive = table.Column<bool>(type: "boolean", nullable: false),
                    review_reason = table.Column<int>(type: "integer", nullable: false),
                    bounding_box = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_extracted_fields", x => x.id);
                    table.ForeignKey(
                        name: "fk_extracted_fields_document_analyses_document_analysis_id",
                        column: x => x.document_analysis_id,
                        principalSchema: "embarance",
                        principalTable: "document_analyses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_document_analyses_claim_document_id",
                schema: "embarance",
                table: "document_analyses",
                column: "claim_document_id");

            migrationBuilder.CreateIndex(
                name: "ix_document_analyses_document_version_id_creation_time",
                schema: "embarance",
                table: "document_analyses",
                columns: new[] { "document_version_id", "creation_time" });

            migrationBuilder.CreateIndex(
                name: "ix_document_analyses_tenant_id_claim_document_id",
                schema: "embarance",
                table: "document_analyses",
                columns: new[] { "tenant_id", "claim_document_id" });

            migrationBuilder.CreateIndex(
                name: "ix_extracted_fields_document_analysis_id",
                schema: "embarance",
                table: "extracted_fields",
                column: "document_analysis_id");

            migrationBuilder.CreateIndex(
                name: "ix_extracted_fields_tenant_id_key_normalized_value",
                schema: "embarance",
                table: "extracted_fields",
                columns: new[] { "tenant_id", "key", "normalized_value" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "extracted_fields",
                schema: "embarance");

            migrationBuilder.DropTable(
                name: "document_analyses",
                schema: "embarance");

            migrationBuilder.DropColumn(
                name: "stage",
                schema: "embarance",
                table: "document_processing_jobs");
        }
    }
}
