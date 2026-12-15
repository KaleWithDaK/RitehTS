using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure_RitehTS.Migrations
{
    /// <inheritdoc />
    public partial class MoveImportanceToResolve : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Importance",
                table: "Resolve",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            // Every Resolve inherits the importance of its ticket.
            migrationBuilder.Sql("""
                UPDATE "Resolve" AS r
                SET "Importance" = t."Importance"
                FROM "Ticket" AS t
                WHERE r."Ticket_ID" = t."Ticket_ID";
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Importance",
                table: "Resolve",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32,
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "Importance",
                table: "Ticket");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Importance",
                table: "Ticket",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            // A ticket gets the importance of its most important Resolve, or NotUrgent if it has none.
            migrationBuilder.Sql("""
                UPDATE "Ticket" AS t
                SET "Importance" = COALESCE((
                    SELECT r."Importance" FROM "Resolve" AS r
                    WHERE r."Ticket_ID" = t."Ticket_ID"
                    ORDER BY CASE r."Importance" WHEN 'AsSoonAsPossible' THEN 0 WHEN 'Urgent' THEN 1 ELSE 2 END
                    LIMIT 1
                ), 'NotUrgent');
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Importance",
                table: "Ticket",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32,
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "Importance",
                table: "Resolve");
        }
    }
}
