using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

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
                    Code = table.Column<string>(type: "text", nullable: false),
                    Length = table.Column<decimal>(type: "numeric", nullable: false),
                    Depth = table.Column<decimal>(type: "numeric", nullable: false),
                    HasShorePower = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_berths", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "closures",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    From = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    To = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_closures", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "harbour_rules",
                columns: table => new
                {
                    ValidFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ChannelDepth = table.Column<decimal>(type: "numeric", nullable: false),
                    UnderKeelClearance = table.Column<decimal>(type: "numeric", nullable: false),
                    BerthClearance = table.Column<decimal>(type: "numeric", nullable: false),
                    Turnaround = table.Column<TimeSpan>(type: "interval", nullable: false),
                    Transit = table.Column<TimeSpan>(type: "interval", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_harbour_rules", x => x.ValidFrom);
                });

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Type = table.Column<string>(type: "text", nullable: false),
                    Payload = table.Column<string>(type: "jsonb", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_outbox_messages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "tide_points",
                columns: table => new
                {
                    At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Height = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tide_points", x => x.At);
                });

            migrationBuilder.CreateTable(
                name: "calls",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    VesselName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Length = table.Column<decimal>(type: "numeric", nullable: false),
                    Draught = table.Column<decimal>(type: "numeric", nullable: false),
                    NeedsShorePower = table.Column<bool>(type: "boolean", nullable: false),
                    RequestedArrival = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    StayMinutes = table.Column<int>(type: "integer", nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    PlannedBerth = table.Column<string>(type: "text", nullable: true),
                    PlannedArrival = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PlannedDeparture = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ChannelFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ChannelUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_calls", x => x.Id);
                    table.ForeignKey(
                        name: "FK_calls_berths_PlannedBerth",
                        column: x => x.PlannedBerth,
                        principalTable: "berths",
                        principalColumn: "Code");
                });

            migrationBuilder.CreateTable(
                name: "call_events",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CallId = table.Column<int>(type: "integer", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Kind = table.Column<string>(type: "text", nullable: false),
                    Details = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_call_events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_call_events_calls_CallId",
                        column: x => x.CallId,
                        principalTable: "calls",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "berths",
                columns: new[] { "Code", "Depth", "HasShorePower", "Length" },
                values: new object[,]
                {
                    { "A", 6.5m, true, 120m },
                    { "B", 5.0m, false, 90m },
                    { "C", 9.0m, true, 180m }
                });

            migrationBuilder.InsertData(
                table: "harbour_rules",
                columns: new[] { "ValidFrom", "BerthClearance", "ChannelDepth", "Transit", "Turnaround", "UnderKeelClearance" },
                values: new object[] { new DateTimeOffset(new DateTime(2027, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0.3m, 5.0m, new TimeSpan(0, 1, 0, 0, 0), new TimeSpan(0, 0, 30, 0, 0), 1.0m });

            migrationBuilder.InsertData(
                table: "tide_points",
                columns: new[] { "At", "Height" },
                values: new object[,]
                {
                    { new DateTimeOffset(new DateTime(2027, 3, 1, 0, 20, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0.6m },
                    { new DateTimeOffset(new DateTime(2027, 3, 1, 6, 30, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 4.4m },
                    { new DateTimeOffset(new DateTime(2027, 3, 1, 12, 45, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0.8m },
                    { new DateTimeOffset(new DateTime(2027, 3, 1, 18, 55, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 4.2m },
                    { new DateTimeOffset(new DateTime(2027, 3, 2, 1, 5, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0.7m },
                    { new DateTimeOffset(new DateTime(2027, 3, 2, 7, 15, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 4.3m },
                    { new DateTimeOffset(new DateTime(2027, 3, 2, 13, 30, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0.9m },
                    { new DateTimeOffset(new DateTime(2027, 3, 2, 19, 40, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 4.1m },
                    { new DateTimeOffset(new DateTime(2027, 3, 3, 1, 50, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0.8m },
                    { new DateTimeOffset(new DateTime(2027, 3, 3, 8, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 4.2m },
                    { new DateTimeOffset(new DateTime(2027, 3, 3, 14, 15, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.0m },
                    { new DateTimeOffset(new DateTime(2027, 3, 3, 20, 25, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 4.0m },
                    { new DateTimeOffset(new DateTime(2027, 3, 4, 2, 35, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0.9m }
                });

            migrationBuilder.CreateIndex(
                name: "IX_call_events_CallId",
                table: "call_events",
                column: "CallId");

            migrationBuilder.CreateIndex(
                name: "IX_calls_PlannedBerth",
                table: "calls",
                column: "PlannedBerth");

            migrationBuilder.CreateIndex(
                name: "IX_calls_PublicId",
                table: "calls",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_calls_Status_ChannelUntil",
                table: "calls",
                columns: new[] { "Status", "ChannelUntil" });

            migrationBuilder.CreateIndex(
                name: "IX_closures_PublicId",
                table: "closures",
                column: "PublicId",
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
                name: "calls");

            migrationBuilder.DropTable(
                name: "berths");
        }
    }
}
