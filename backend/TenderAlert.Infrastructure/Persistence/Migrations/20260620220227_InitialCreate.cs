using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenderAlert.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AlertLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SmmeProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenderMatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Delivered = table.Column<bool>(type: "bit", nullable: false),
                    Error = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SentUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SmmeProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    RegistrationNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CsdNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CidbGrading = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BbbeeLevel = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CapabilityStatement = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Keywords = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Provinces = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MinContractValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    MaxContractValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    WhatsAppNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Tier = table.Column<int>(type: "int", nullable: false),
                    AlertsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AlertThreshold = table.Column<int>(type: "int", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmmeProfiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SyncRuns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReleasesFetched = table.Column<int>(type: "int", nullable: false),
                    TendersUpserted = table.Column<int>(type: "int", nullable: false),
                    Success = table.Column<bool>(type: "bit", nullable: false),
                    Error = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyncRuns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tenders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ocid = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Category = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MainProcurementCategory = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Province = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    DeliveryLocation = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EligibilityCriteria = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SpecialConditions = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProcuringEntityName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BuyerName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EstimatedValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TenderPeriodStart = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TenderPeriodEnd = table.Column<DateTime>(type: "datetime2", nullable: true),
                    HasBriefingSession = table.Column<bool>(type: "bit", nullable: false),
                    BriefingCompulsory = table.Column<bool>(type: "bit", nullable: false),
                    BriefingDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BriefingVenue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContactName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContactEmail = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContactPhone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DocumentsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FirstSeenUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tenders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TenderMatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SmmeProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AlertSent = table.Column<bool>(type: "bit", nullable: false),
                    AlertSentUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReminderSentUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenderMatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TenderMatches_SmmeProfiles_SmmeProfileId",
                        column: x => x.SmmeProfileId,
                        principalTable: "SmmeProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TenderMatches_Tenders_TenderId",
                        column: x => x.TenderId,
                        principalTable: "Tenders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AlertLogs_SmmeProfileId_SentUtc",
                table: "AlertLogs",
                columns: new[] { "SmmeProfileId", "SentUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_TenderMatches_SmmeProfileId",
                table: "TenderMatches",
                column: "SmmeProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_TenderMatches_TenderId_SmmeProfileId",
                table: "TenderMatches",
                columns: new[] { "TenderId", "SmmeProfileId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tenders_Ocid",
                table: "Tenders",
                column: "Ocid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tenders_Province",
                table: "Tenders",
                column: "Province");

            migrationBuilder.CreateIndex(
                name: "IX_Tenders_TenderPeriodEnd",
                table: "Tenders",
                column: "TenderPeriodEnd");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlertLogs");

            migrationBuilder.DropTable(
                name: "SyncRuns");

            migrationBuilder.DropTable(
                name: "TenderMatches");

            migrationBuilder.DropTable(
                name: "SmmeProfiles");

            migrationBuilder.DropTable(
                name: "Tenders");
        }
    }
}
