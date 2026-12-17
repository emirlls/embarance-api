using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Embarance.Migrations
{
    /// <inheritdoc />
    public partial class ClaimFindings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "has_poor_text",
                schema: "embarance",
                table: "document_analyses",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Analyses stored before this column: the same rule as DocumentAnalysis (no page with text, or poor OCR).
            migrationBuilder.Sql("""
                UPDATE embarance.document_analyses a SET has_poor_text = TRUE
                WHERE EXISTS (SELECT 1 FROM embarance.document_pages p
                              WHERE p.document_version_id = a.document_version_id AND p.ocr_confidence < 0.6)
                   OR NOT EXISTS (SELECT 1 FROM embarance.document_pages p
                                  WHERE p.document_version_id = a.document_version_id AND p.text ~ '[[:alnum:]]');
                """);

            migrationBuilder.CreateTable(
                name: "claim_analyses",
                schema: "embarance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    claim_file_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    requested_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    due_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    attempt_count = table.Column<int>(type: "integer", nullable: false),
                    started_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    lease_expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_error_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    summary = table.Column<string>(type: "jsonb", nullable: false),
                    summary_model = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    summary_prompt_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    summary_warning = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_claim_analyses", x => x.id);
                    table.ForeignKey(
                        name: "fk_claim_analyses_claim_files_claim_file_id",
                        column: x => x.claim_file_id,
                        principalSchema: "embarance",
                        principalTable: "claim_files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "claim_findings",
                schema: "embarance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    claim_file_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    rule_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    field_key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    category = table.Column<int>(type: "integer", nullable: true),
                    subject = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    fingerprint = table.Column<string>(type: "character varying(1200)", maxLength: 1200, nullable: false),
                    severity = table.Column<int>(type: "integer", nullable: false),
                    confidence = table.Column<double>(type: "double precision", nullable: false),
                    evidence = table.Column<string>(type: "jsonb", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    detected_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    retired_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    review_status = table.Column<int>(type: "integer", nullable: false),
                    review_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    reviewed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reviewed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_claim_findings", x => x.id);
                    table.ForeignKey(
                        name: "fk_claim_findings_claim_files_claim_file_id",
                        column: x => x.claim_file_id,
                        principalSchema: "embarance",
                        principalTable: "claim_files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "claim_requirement_sets",
                schema: "embarance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    documents = table.Column<string>(type: "jsonb", nullable: false),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true),
                    last_modification_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_claim_requirement_sets", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_claim_analyses_claim_file_id",
                schema: "embarance",
                table: "claim_analyses",
                column: "claim_file_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_claim_analyses_status_due_at",
                schema: "embarance",
                table: "claim_analyses",
                columns: new[] { "status", "due_at" });

            migrationBuilder.CreateIndex(
                name: "ix_claim_findings_claim_file_id_fingerprint",
                schema: "embarance",
                table: "claim_findings",
                columns: new[] { "claim_file_id", "fingerprint" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_claim_findings_tenant_id_is_active_review_status",
                schema: "embarance",
                table: "claim_findings",
                columns: new[] { "tenant_id", "is_active", "review_status" });

            migrationBuilder.CreateIndex(
                name: "ix_claim_requirement_sets_tenant_id",
                schema: "embarance",
                table: "claim_requirement_sets",
                column: "tenant_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "claim_analyses",
                schema: "embarance");

            migrationBuilder.DropTable(
                name: "claim_findings",
                schema: "embarance");

            migrationBuilder.DropTable(
                name: "claim_requirement_sets",
                schema: "embarance");

            migrationBuilder.DropColumn(
                name: "has_poor_text",
                schema: "embarance",
                table: "document_analyses");
        }
    }
}
