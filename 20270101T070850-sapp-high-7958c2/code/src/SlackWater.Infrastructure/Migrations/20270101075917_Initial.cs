using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SlackWater.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "berths",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "text", nullable: false),
                    length = table.Column<decimal>(type: "numeric", nullable: false),
                    depth = table.Column<decimal>(type: "numeric", nullable: false),
                    has_shore_power = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_berths", x => x.id);
                    table.UniqueConstraint("AK_berths_code", x => x.code);
                });

            migrationBuilder.CreateTable(
                name: "closures",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    to = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_closures", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "harbour_rules",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    valid_from = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    channel_depth = table.Column<decimal>(type: "numeric", nullable: false),
                    under_keel_clearance = table.Column<decimal>(type: "numeric", nullable: false),
                    berth_clearance = table.Column<decimal>(type: "numeric", nullable: false),
                    turnaround = table.Column<TimeSpan>(type: "interval", nullable: false),
                    transit = table.Column<TimeSpan>(type: "interval", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_harbour_rules", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    payload = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_outbox_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tide_points",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    height = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tide_points", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "ship_calls",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    vessel_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    length = table.Column<decimal>(type: "numeric", nullable: false),
                    draught = table.Column<decimal>(type: "numeric", nullable: false),
                    needs_shore_power = table.Column<bool>(type: "boolean", nullable: false),
                    requested_arrival = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    stay_minutes = table.Column<int>(type: "integer", nullable: false),
                    priority = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    planned_berth = table.Column<string>(type: "text", nullable: true),
                    planned_arrival = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revision = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ship_calls", x => x.id);
                    table.ForeignKey(
                        name: "FK_ship_calls_berths_planned_berth",
                        column: x => x.planned_berth,
                        principalTable: "berths",
                        principalColumn: "code");
                });

            migrationBuilder.CreateTable(
                name: "call_events",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    details = table.Column<string>(type: "text", nullable: false),
                    call_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_call_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_call_events_ship_calls_call_id",
                        column: x => x.call_id,
                        principalTable: "ship_calls",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_call_events_call_id",
                table: "call_events",
                column: "call_id");

            migrationBuilder.CreateIndex(
                name: "IX_closures_from_to",
                table: "closures",
                columns: new[] { "from", "to" });

            migrationBuilder.CreateIndex(
                name: "IX_closures_public_id",
                table: "closures",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_harbour_rules_valid_from",
                table: "harbour_rules",
                column: "valid_from",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_public_id",
                table: "outbox_messages",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ship_calls_planned_berth",
                table: "ship_calls",
                column: "planned_berth");

            migrationBuilder.CreateIndex(
                name: "IX_ship_calls_public_id",
                table: "ship_calls",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ship_calls_status_planned_arrival",
                table: "ship_calls",
                columns: new[] { "status", "planned_arrival" });

            migrationBuilder.CreateIndex(
                name: "IX_tide_points_at",
                table: "tide_points",
                column: "at",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "call_events");

            migrationBuilder.DropTable(
                name: "closures");

            migrationBuilder.DropTable(
                name: "harbour_rules");

            migrationBuilder.DropTable(
                name: "outbox_messages");

            migrationBuilder.DropTable(
                name: "tide_points");

            migrationBuilder.DropTable(
                name: "ship_calls");

            migrationBuilder.DropTable(
                name: "berths");
        }
    }
}
