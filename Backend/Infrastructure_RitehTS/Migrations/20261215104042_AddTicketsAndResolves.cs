using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure_RitehTS.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketsAndResolves : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_Role_User_ID_Departement_ID",
                table: "Role",
                columns: new[] { "User_ID", "Departement_ID" });

            migrationBuilder.CreateTable(
                name: "Ticket",
                columns: table => new
                {
                    Ticket_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    User_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TicketName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TicketBody = table.Column<string>(type: "text", nullable: false),
                    Importance = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResolvedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ticket", x => x.Ticket_ID);
                    table.ForeignKey(
                        name: "FK_Ticket_User_User_ID",
                        column: x => x.User_ID,
                        principalTable: "User",
                        principalColumn: "User_ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Resolve",
                columns: table => new
                {
                    Resolve_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    Ticket_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    Departement_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    User_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    State = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Resolve", x => x.Resolve_ID);
                    table.ForeignKey(
                        name: "FK_Resolve_Role_User_ID_Departement_ID",
                        columns: x => new { x.User_ID, x.Departement_ID },
                        principalTable: "Role",
                        principalColumns: new[] { "User_ID", "Departement_ID" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Resolve_Ticket_Ticket_ID",
                        column: x => x.Ticket_ID,
                        principalTable: "Ticket",
                        principalColumn: "Ticket_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Resolve_Ticket_ID_User_ID",
                table: "Resolve",
                columns: new[] { "Ticket_ID", "User_ID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Resolve_User_ID_Departement_ID",
                table: "Resolve",
                columns: new[] { "User_ID", "Departement_ID" });

            migrationBuilder.CreateIndex(
                name: "IX_Ticket_ResolvedAt",
                table: "Ticket",
                column: "ResolvedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Ticket_User_ID",
                table: "Ticket",
                column: "User_ID");

            // Resolve.User_ID must belong to a Serviceman (not a DepartamentLead) of the same departement.
            migrationBuilder.Sql("""
                CREATE FUNCTION resolve_require_serviceman() RETURNS trigger AS $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM "Role"
                        WHERE "User_ID" = NEW."User_ID"
                          AND "Departement_ID" = NEW."Departement_ID"
                          AND "Role" = 'Serviceman'
                    ) THEN
                        RAISE EXCEPTION 'User % is not a Serviceman in departement %', NEW."User_ID", NEW."Departement_ID"
                            USING ERRCODE = 'foreign_key_violation';
                    END IF;
                    RETURN NEW;
                END;
                $$ LANGUAGE plpgsql;

                CREATE TRIGGER "TR_Resolve_RequireServiceman"
                    BEFORE INSERT OR UPDATE OF "User_ID", "Departement_ID" ON "Resolve"
                    FOR EACH ROW EXECUTE FUNCTION resolve_require_serviceman();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TR_Resolve_RequireServiceman" ON "Resolve";
                DROP FUNCTION IF EXISTS resolve_require_serviceman();
                """);

            migrationBuilder.DropTable(
                name: "Resolve");

            migrationBuilder.DropTable(
                name: "Ticket");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Role_User_ID_Departement_ID",
                table: "Role");
        }
    }
}
