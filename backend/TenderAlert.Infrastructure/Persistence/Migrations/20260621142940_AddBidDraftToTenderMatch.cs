using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenderAlert.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBidDraftToTenderMatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BidDraft",
                table: "TenderMatches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "BidDraftedUtc",
                table: "TenderMatches",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BidDraft",
                table: "TenderMatches");

            migrationBuilder.DropColumn(
                name: "BidDraftedUtc",
                table: "TenderMatches");
        }
    }
}
