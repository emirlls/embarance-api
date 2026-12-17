using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Embarance.Migrations
{
    /// <inheritdoc />
    public partial class HumanReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "rejected_at",
                schema: "embarance",
                table: "claim_documents",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "rejected_by_user_id",
                schema: "embarance",
                table: "claim_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "review_completed_at",
                schema: "embarance",
                table: "claim_documents",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "review_completed_by_user_id",
                schema: "embarance",
                table: "claim_documents",
                type: "uuid",
                nullable: true);

            // Documents rejected before this was recorded: their last change is the closest known time and person.
            migrationBuilder.Sql(
                "UPDATE embarance.claim_documents SET rejected_at = COALESCE(last_modification_time, creation_time), " +
                "rejected_by_user_id = last_modifier_id WHERE status = 6;");

            migrationBuilder.CreateTable(
                name: "claim_notes",
                schema: "embarance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    claim_file_id = table.Column<Guid>(type: "uuid", nullable: false),
                    text = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true),
                    last_modification_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    deleter_id = table.Column<Guid>(type: "uuid", nullable: true),
                    deletion_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_claim_notes", x => x.id);
                    table.ForeignKey(
                        name: "fk_claim_notes_claim_files_claim_file_id",
                        column: x => x.claim_file_id,
                        principalSchema: "embarance",
                        principalTable: "claim_files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "claim_tasks",
                schema: "embarance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    claim_file_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    assigned_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    due_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    closed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    closed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true),
                    last_modification_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    deleter_id = table.Column<Guid>(type: "uuid", nullable: true),
                    deletion_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_claim_tasks", x => x.id);
                    table.ForeignKey(
                        name: "fk_claim_tasks_claim_files_claim_file_id",
                        column: x => x.claim_file_id,
                        principalSchema: "embarance",
                        principalTable: "claim_files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "field_decisions",
                schema: "embarance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    claim_file_id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    field_key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    field_type = table.Column<int>(type: "integer", nullable: false),
                    is_sensitive = table.Column<bool>(type: "boolean", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    value = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    normalized_value = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    extracted_field_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decided_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decided_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_decisions", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_decisions_claim_documents_claim_document_id",
                        column: x => x.claim_document_id,
                        principalSchema: "embarance",
                        principalTable: "claim_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_decisions_claim_files_claim_file_id",
                        column: x => x.claim_file_id,
                        principalSchema: "embarance",
                        principalTable: "claim_files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_decisions_document_versions_document_version_id",
                        column: x => x.document_version_id,
                        principalSchema: "embarance",
                        principalTable: "document_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_claim_notes_claim_file_id_creation_time",
                schema: "embarance",
                table: "claim_notes",
                columns: new[] { "claim_file_id", "creation_time" });

            migrationBuilder.CreateIndex(
                name: "ix_claim_tasks_claim_file_id_creation_time",
                schema: "embarance",
                table: "claim_tasks",
                columns: new[] { "claim_file_id", "creation_time" });

            migrationBuilder.CreateIndex(
                name: "ix_claim_tasks_tenant_id_assigned_user_id_status_due_at",
                schema: "embarance",
                table: "claim_tasks",
                columns: new[] { "tenant_id", "assigned_user_id", "status", "due_at" });

            migrationBuilder.CreateIndex(
                name: "ix_field_decisions_claim_document_id",
                schema: "embarance",
                table: "field_decisions",
                column: "claim_document_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_decisions_claim_file_id_decided_at",
                schema: "embarance",
                table: "field_decisions",
                columns: new[] { "claim_file_id", "decided_at" });

            migrationBuilder.CreateIndex(
                name: "ix_field_decisions_document_version_id_field_key_decided_at",
                schema: "embarance",
                table: "field_decisions",
                columns: new[] { "document_version_id", "field_key", "decided_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "claim_notes",
                schema: "embarance");

            migrationBuilder.DropTable(
                name: "claim_tasks",
                schema: "embarance");

            migrationBuilder.DropTable(
                name: "field_decisions",
                schema: "embarance");

            migrationBuilder.DropColumn(
                name: "rejected_at",
                schema: "embarance",
                table: "claim_documents");

            migrationBuilder.DropColumn(
                name: "rejected_by_user_id",
                schema: "embarance",
                table: "claim_documents");

            migrationBuilder.DropColumn(
                name: "review_completed_at",
                schema: "embarance",
                table: "claim_documents");

            migrationBuilder.DropColumn(
                name: "review_completed_by_user_id",
                schema: "embarance",
                table: "claim_documents");
        }
    }
}
