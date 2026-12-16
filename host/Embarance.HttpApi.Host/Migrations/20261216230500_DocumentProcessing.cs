using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Embarance.Migrations
{
    /// <inheritdoc />
    public partial class DocumentProcessing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "document_pages",
                schema: "embarance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    claim_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    page_number = table.Column<int>(type: "integer", nullable: false),
                    method = table.Column<int>(type: "integer", nullable: false),
                    text = table.Column<string>(type: "text", nullable: false),
                    ocr_confidence = table.Column<double>(type: "double precision", nullable: true),
                    blocks = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_document_pages", x => x.id);
                    table.ForeignKey(
                        name: "fk_document_pages_document_versions_document_version_id",
                        column: x => x.document_version_id,
                        principalSchema: "embarance",
                        principalTable: "document_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "document_processing_jobs",
                schema: "embarance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    claim_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    attempt_count = table.Column<int>(type: "integer", nullable: false),
                    next_attempt_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    lease_expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    started_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_error_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    engine_name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    engine_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_document_processing_jobs", x => x.id);
                    table.ForeignKey(
                        name: "fk_document_processing_jobs_claim_documents_claim_document_id",
                        column: x => x.claim_document_id,
                        principalSchema: "embarance",
                        principalTable: "claim_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_document_processing_jobs_document_versions_document_version~",
                        column: x => x.document_version_id,
                        principalSchema: "embarance",
                        principalTable: "document_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_document_pages_document_version_id_page_number",
                schema: "embarance",
                table: "document_pages",
                columns: new[] { "document_version_id", "page_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_document_pages_tenant_id_claim_document_id",
                schema: "embarance",
                table: "document_pages",
                columns: new[] { "tenant_id", "claim_document_id" });

            migrationBuilder.CreateIndex(
                name: "ix_document_processing_jobs_claim_document_id",
                schema: "embarance",
                table: "document_processing_jobs",
                column: "claim_document_id");

            migrationBuilder.CreateIndex(
                name: "ix_document_processing_jobs_document_version_id",
                schema: "embarance",
                table: "document_processing_jobs",
                column: "document_version_id");

            migrationBuilder.CreateIndex(
                name: "ix_document_processing_jobs_status_next_attempt_at",
                schema: "embarance",
                table: "document_processing_jobs",
                columns: new[] { "status", "next_attempt_at" });

            migrationBuilder.CreateIndex(
                name: "ix_document_processing_jobs_tenant_id_claim_document_id",
                schema: "embarance",
                table: "document_processing_jobs",
                columns: new[] { "tenant_id", "claim_document_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "document_pages",
                schema: "embarance");

            migrationBuilder.DropTable(
                name: "document_processing_jobs",
                schema: "embarance");
        }
    }
}
