using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinishLine.API.Migrations
{
    /// <inheritdoc />
    public partial class MoveSeededEventsToUpcomingDates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "EventID",
                keyValue: 2,
                column: "EventDate",
                value: new DateOnly(2027, 2, 13));

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "EventID",
                keyValue: 3,
                column: "EventDate",
                value: new DateOnly(2027, 4, 17));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "EventID",
                keyValue: 2,
                column: "EventDate",
                value: new DateOnly(2026, 6, 6));

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "EventID",
                keyValue: 3,
                column: "EventDate",
                value: new DateOnly(2026, 9, 12));
        }
    }
}
