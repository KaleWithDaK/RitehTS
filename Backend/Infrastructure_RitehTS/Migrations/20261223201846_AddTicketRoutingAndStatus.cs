using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure_RitehTS.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketRoutingAndStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SystemRole",
                table: "User",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Category_ID",
                table: "Ticket",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Departement_ID",
                table: "Ticket",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Location_ID",
                table: "Ticket",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentTicket_ID",
                table: "Ticket",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReportedByUser_ID",
                table: "Ticket",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Ticket",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Open");

            migrationBuilder.AddColumn<DateTime>(
                name: "Deadline",
                table: "Resolve",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EstimatedHours",
                table: "Resolve",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "HoursSpent",
                table: "Resolve",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "Resolve",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            // Existing tickets belong to a departement working on them (unassigned ones stay without one),
            // and their status follows from their Resolves.
            migrationBuilder.Sql("""
                UPDATE "Ticket" AS t
                SET "Departement_ID" = (
                        SELECT r."Departement_ID" FROM "Resolve" AS r
                        WHERE r."Ticket_ID" = t."Ticket_ID"
                        ORDER BY r."Resolve_ID"
                        LIMIT 1
                    ),
                    "Status" = CASE
                        WHEN t."ResolvedAt" IS NOT NULL THEN 'Resolved'
                        WHEN EXISTS (SELECT 1 FROM "Resolve" AS r WHERE r."Ticket_ID" = t."Ticket_ID" AND r."State" <> 'NotFixed') THEN 'InProgress'
                        WHEN EXISTS (SELECT 1 FROM "Resolve" AS r WHERE r."Ticket_ID" = t."Ticket_ID") THEN 'Received'
                        ELSE 'Open'
                    END;
                """);

            migrationBuilder.CreateTable(
                name: "Category",
                columns: table => new
                {
                    Category_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ParentCategory_ID = table.Column<Guid>(type: "uuid", nullable: true),
                    Departement_ID = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Category", x => x.Category_ID);
                    table.ForeignKey(
                        name: "FK_Category_Category_ParentCategory_ID",
                        column: x => x.ParentCategory_ID,
                        principalTable: "Category",
                        principalColumn: "Category_ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Category_Departement_Departement_ID",
                        column: x => x.Departement_ID,
                        principalTable: "Departement",
                        principalColumn: "Departement_ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Location",
                columns: table => new
                {
                    Location_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    LocationName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Location", x => x.Location_ID);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ticket_Category_ID",
                table: "Ticket",
                column: "Category_ID");

            migrationBuilder.CreateIndex(
                name: "IX_Ticket_Departement_ID",
                table: "Ticket",
                column: "Departement_ID");

            migrationBuilder.CreateIndex(
                name: "IX_Ticket_Location_ID",
                table: "Ticket",
                column: "Location_ID");

            migrationBuilder.CreateIndex(
                name: "IX_Ticket_ParentTicket_ID",
                table: "Ticket",
                column: "ParentTicket_ID");

            migrationBuilder.CreateIndex(
                name: "IX_Ticket_ReportedByUser_ID",
                table: "Ticket",
                column: "ReportedByUser_ID");

            migrationBuilder.CreateIndex(
                name: "IX_Ticket_Status",
                table: "Ticket",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Category_Departement_ID",
                table: "Category",
                column: "Departement_ID");

            migrationBuilder.CreateIndex(
                name: "IX_Category_ParentCategory_ID_CategoryName",
                table: "Category",
                columns: new[] { "ParentCategory_ID", "CategoryName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Location_LocationName",
                table: "Location",
                column: "LocationName",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Ticket_Category_Category_ID",
                table: "Ticket",
                column: "Category_ID",
                principalTable: "Category",
                principalColumn: "Category_ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Ticket_Departement_Departement_ID",
                table: "Ticket",
                column: "Departement_ID",
                principalTable: "Departement",
                principalColumn: "Departement_ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Ticket_Location_Location_ID",
                table: "Ticket",
                column: "Location_ID",
                principalTable: "Location",
                principalColumn: "Location_ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Ticket_Ticket_ParentTicket_ID",
                table: "Ticket",
                column: "ParentTicket_ID",
                principalTable: "Ticket",
                principalColumn: "Ticket_ID",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Ticket_User_ReportedByUser_ID",
                table: "Ticket",
                column: "ReportedByUser_ID",
                principalTable: "User",
                principalColumn: "User_ID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The previous version does not know this state.
            migrationBuilder.Sql("""UPDATE "Resolve" SET "State" = 'NotFixed' WHERE "State" = 'InProgress';""");

            migrationBuilder.DropForeignKey(
                name: "FK_Ticket_Category_Category_ID",
                table: "Ticket");

            migrationBuilder.DropForeignKey(
                name: "FK_Ticket_Departement_Departement_ID",
                table: "Ticket");

            migrationBuilder.DropForeignKey(
                name: "FK_Ticket_Location_Location_ID",
                table: "Ticket");

            migrationBuilder.DropForeignKey(
                name: "FK_Ticket_Ticket_ParentTicket_ID",
                table: "Ticket");

            migrationBuilder.DropForeignKey(
                name: "FK_Ticket_User_ReportedByUser_ID",
                table: "Ticket");

            migrationBuilder.DropTable(
                name: "Category");

            migrationBuilder.DropTable(
                name: "Location");

            migrationBuilder.DropIndex(
                name: "IX_Ticket_Category_ID",
                table: "Ticket");

            migrationBuilder.DropIndex(
                name: "IX_Ticket_Departement_ID",
                table: "Ticket");

            migrationBuilder.DropIndex(
                name: "IX_Ticket_Location_ID",
                table: "Ticket");

            migrationBuilder.DropIndex(
                name: "IX_Ticket_ParentTicket_ID",
                table: "Ticket");

            migrationBuilder.DropIndex(
                name: "IX_Ticket_ReportedByUser_ID",
                table: "Ticket");

            migrationBuilder.DropIndex(
                name: "IX_Ticket_Status",
                table: "Ticket");

            migrationBuilder.DropColumn(
                name: "SystemRole",
                table: "User");

            migrationBuilder.DropColumn(
                name: "Category_ID",
                table: "Ticket");

            migrationBuilder.DropColumn(
                name: "Departement_ID",
                table: "Ticket");

            migrationBuilder.DropColumn(
                name: "Location_ID",
                table: "Ticket");

            migrationBuilder.DropColumn(
                name: "ParentTicket_ID",
                table: "Ticket");

            migrationBuilder.DropColumn(
                name: "ReportedByUser_ID",
                table: "Ticket");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Ticket");

            migrationBuilder.DropColumn(
                name: "Deadline",
                table: "Resolve");

            migrationBuilder.DropColumn(
                name: "EstimatedHours",
                table: "Resolve");

            migrationBuilder.DropColumn(
                name: "HoursSpent",
                table: "Resolve");

            migrationBuilder.DropColumn(
                name: "Note",
                table: "Resolve");
        }
    }
}
