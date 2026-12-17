using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FinishLine.API.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Organisers",
                columns: table => new
                {
                    OrganiserID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Organisers", x => x.OrganiserID);
                });

            migrationBuilder.CreateTable(
                name: "Participants",
                columns: table => new
                {
                    ParticipantID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Participants", x => x.ParticipantID);
                });

            migrationBuilder.CreateTable(
                name: "Events",
                columns: table => new
                {
                    EventID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganiserID = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    EventDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DistanceKm = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Events", x => x.EventID);
                    table.CheckConstraint("CK_Events_DistanceKm", "[DistanceKm] > 0");
                    table.CheckConstraint("CK_Events_EventType", "[EventType] IN ('Run','Walk','Cycle')");
                    table.ForeignKey(
                        name: "FK_Events_Organisers_OrganiserID",
                        column: x => x.OrganiserID,
                        principalTable: "Organisers",
                        principalColumn: "OrganiserID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    CategoryID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventID = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DistanceKm = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    MaxParticipants = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.CategoryID);
                    table.CheckConstraint("CK_Categories_DistanceKm", "[DistanceKm] > 0");
                    table.CheckConstraint("CK_Categories_MaxParticipants", "[MaxParticipants] > 0");
                    table.ForeignKey(
                        name: "FK_Categories_Events_EventID",
                        column: x => x.EventID,
                        principalTable: "Events",
                        principalColumn: "EventID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Enrolments",
                columns: table => new
                {
                    EnrolmentID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ParticipantID = table.Column<int>(type: "int", nullable: false),
                    CategoryID = table.Column<int>(type: "int", nullable: false),
                    EnrolmentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Enrolments", x => x.EnrolmentID);
                    table.CheckConstraint("CK_Enrolments_Status", "[Status] IN ('Registered','Cancelled')");
                    table.ForeignKey(
                        name: "FK_Enrolments_Categories_CategoryID",
                        column: x => x.CategoryID,
                        principalTable: "Categories",
                        principalColumn: "CategoryID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Enrolments_Participants_ParticipantID",
                        column: x => x.ParticipantID,
                        principalTable: "Participants",
                        principalColumn: "ParticipantID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Results",
                columns: table => new
                {
                    ResultID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EnrolmentID = table.Column<int>(type: "int", nullable: false),
                    FinishTime = table.Column<TimeSpan>(type: "time", nullable: true),
                    Position = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Results", x => x.ResultID);
                    table.CheckConstraint("CK_Results_Position", "[Position] IS NULL OR [Position] > 0");
                    table.CheckConstraint("CK_Results_Status", "[Status] IN ('Finished','DNF','DSQ')");
                    table.ForeignKey(
                        name: "FK_Results_Enrolments_EnrolmentID",
                        column: x => x.EnrolmentID,
                        principalTable: "Enrolments",
                        principalColumn: "EnrolmentID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Organisers",
                columns: new[] { "OrganiserID", "Email", "Name", "PasswordHash", "Phone" },
                values: new object[,]
                {
                    { 1, "thabo.mokoena@finishline.co.za", "Thabo Mokoena", "AQAAAAIAAYagAAAAEIngwT+mUvUtkfyQ1Wi3AHB3yWeqQHN0SPDn/TuEFrh8l9oDlU+xB3se4XvIDyQCjw==", "0711234567" },
                    { 2, "lindiwe.dube@finishline.co.za", "Lindiwe Dube", "AQAAAAIAAYagAAAAEJeVmPYx2KnbgIUcyRkN//ABPsmcSzxvOKy0CeSt+fSxoxRtJMpg3zL7miX890jVSw==", "0827654321" }
                });

            migrationBuilder.InsertData(
                table: "Participants",
                columns: new[] { "ParticipantID", "DateOfBirth", "Email", "Name", "PasswordHash" },
                values: new object[,]
                {
                    { 1, new DateOnly(1995, 3, 14), "sipho.nkosi@example.com", "Sipho Nkosi", "AQAAAAIAAYagAAAAEKHHTnGUCHs6D7uTHbJMmZc5TEEout55n3i782ygbxOUYva/3nstDjrcFHWFIq1QrA==" },
                    { 2, new DateOnly(1998, 11, 2), "amahle.zulu@example.com", "Amahle Zulu", "AQAAAAIAAYagAAAAEOciEhCVx5mMcDrN03GD7oLZ/aEvREEDgGwpsmnghuAVoMf3rhFfNuxGgaFI2JC8iw==" }
                });

            migrationBuilder.InsertData(
                table: "Events",
                columns: new[] { "EventID", "Description", "DistanceKm", "EventDate", "EventType", "Location", "Name", "OrganiserID" },
                values: new object[,]
                {
                    { 1, "A family-friendly annual fun run through the city park.", 10.00m, new DateOnly(2026, 4, 18), "Run", "Pretoria, City Park", "City Park Fun Run", 1 },
                    { 2, "A scenic half marathon starting at sunrise.", 21.10m, new DateOnly(2026, 6, 6), "Run", "Johannesburg, Emmarentia", "Sunrise Half Marathon", 1 },
                    { 3, "A trail running event along the Durban coastline.", 30.00m, new DateOnly(2026, 9, 12), "Run", "Durban, Beachfront", "Coastal Trail Challenge", 2 }
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "CategoryID", "DistanceKm", "EventID", "MaxParticipants", "Name" },
                values: new object[,]
                {
                    { 1, 5.00m, 1, 200, "5km Fun Run" },
                    { 2, 10.00m, 1, 150, "10km Run" },
                    { 3, 21.10m, 2, 300, "21.1km Half" },
                    { 4, 10.00m, 2, 200, "10km Run" },
                    { 5, 15.00m, 3, 100, "15km Trail" },
                    { 6, 30.00m, 3, 80, "30km Trail" }
                });

            migrationBuilder.InsertData(
                table: "Enrolments",
                columns: new[] { "EnrolmentID", "CategoryID", "EnrolmentDate", "ParticipantID", "Status" },
                values: new object[,]
                {
                    { 1, 1, new DateTime(2026, 3, 1, 9, 0, 0, 0, DateTimeKind.Utc), 1, "Registered" },
                    { 2, 3, new DateTime(2026, 5, 1, 9, 0, 0, 0, DateTimeKind.Utc), 1, "Registered" },
                    { 3, 2, new DateTime(2026, 3, 5, 14, 30, 0, 0, DateTimeKind.Utc), 2, "Registered" },
                    { 4, 5, new DateTime(2026, 8, 1, 11, 15, 0, 0, DateTimeKind.Utc), 2, "Cancelled" }
                });

            migrationBuilder.InsertData(
                table: "Results",
                columns: new[] { "ResultID", "EnrolmentID", "FinishTime", "Position", "Status" },
                values: new object[,]
                {
                    { 1, 1, new TimeSpan(0, 0, 24, 32, 0), 5, "Finished" },
                    { 2, 3, new TimeSpan(0, 0, 52, 10, 0), 12, "Finished" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Categories_EventID",
                table: "Categories",
                column: "EventID");

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_CategoryID",
                table: "Enrolments",
                column: "CategoryID");

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_ParticipantID_CategoryID",
                table: "Enrolments",
                columns: new[] { "ParticipantID", "CategoryID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Events_OrganiserID",
                table: "Events",
                column: "OrganiserID");

            migrationBuilder.CreateIndex(
                name: "IX_Organisers_Email",
                table: "Organisers",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Participants_Email",
                table: "Participants",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Results_EnrolmentID",
                table: "Results",
                column: "EnrolmentID",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Results");

            migrationBuilder.DropTable(
                name: "Enrolments");

            migrationBuilder.DropTable(
                name: "Categories");

            migrationBuilder.DropTable(
                name: "Participants");

            migrationBuilder.DropTable(
                name: "Events");

            migrationBuilder.DropTable(
                name: "Organisers");
        }
    }
}
