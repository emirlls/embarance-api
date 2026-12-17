using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Embarance.Migrations
{
    /// <inheritdoc />
    public partial class FindingReviewHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "review_history",
                schema: "embarance",
                table: "claim_findings",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<Guid>(
                name: "run_id",
                schema: "embarance",
                table: "claim_analyses",
                type: "uuid",
                nullable: true);

            // Decisions taken before the history existed become its first entry.
            migrationBuilder.Sql("""
                UPDATE embarance.claim_findings
                SET review_history = jsonb_build_array(jsonb_build_object(
                    'status', CASE review_status WHEN 1 THEN 'Confirmed' WHEN 2 THEN 'Dismissed' ELSE 'Open' END,
                    'note', review_note,
                    'userId', reviewed_by_user_id,
                    'at', reviewed_at))
                WHERE reviewed_at IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "review_history",
                schema: "embarance",
                table: "claim_findings");

            migrationBuilder.DropColumn(
                name: "run_id",
                schema: "embarance",
                table: "claim_analyses");
        }
    }
}
