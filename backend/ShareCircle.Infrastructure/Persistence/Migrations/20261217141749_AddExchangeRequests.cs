using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShareCircle.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExchangeRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExchangeRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedListingId = table.Column<Guid>(type: "uuid", nullable: false),
                    OfferedListingId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequesterId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RequesterConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    OwnerConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExchangeRequests", x => x.Id);
                    table.CheckConstraint("CK_ExchangeRequests_DifferentListings", "\"RequestedListingId\" <> \"OfferedListingId\"");
                    table.CheckConstraint("CK_ExchangeRequests_Status", "\"Status\" IN ('Pending', 'Approved', 'Declined', 'Cancelled', 'Completed')");
                    table.ForeignKey(
                        name: "FK_ExchangeRequests_AspNetUsers_RequesterId",
                        column: x => x.RequesterId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExchangeRequests_ItemListings_OfferedListingId",
                        column: x => x.OfferedListingId,
                        principalTable: "ItemListings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExchangeRequests_ItemListings_RequestedListingId",
                        column: x => x.RequestedListingId,
                        principalTable: "ItemListings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExchangeRequests_OfferedListingId_Status",
                table: "ExchangeRequests",
                columns: new[] { "OfferedListingId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ExchangeRequests_RequestedListingId_Status",
                table: "ExchangeRequests",
                columns: new[] { "RequestedListingId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ExchangeRequests_RequesterId_CreatedAt_Id",
                table: "ExchangeRequests",
                columns: new[] { "RequesterId", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ExchangeRequests_RequesterId_RequestedListingId_OfferedList~",
                table: "ExchangeRequests",
                columns: new[] { "RequesterId", "RequestedListingId", "OfferedListingId" },
                unique: true,
                filter: "\"Status\" IN ('Pending', 'Approved')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExchangeRequests");
        }
    }
}
