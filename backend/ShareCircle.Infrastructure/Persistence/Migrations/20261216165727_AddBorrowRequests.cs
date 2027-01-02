using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShareCircle.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBorrowRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BorrowRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ListingId = table.Column<Guid>(type: "uuid", nullable: false),
                    BorrowerId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BorrowRequests", x => x.Id);
                    table.CheckConstraint("CK_BorrowRequests_DateRange", "\"EndDate\" > \"StartDate\"");
                    table.CheckConstraint("CK_BorrowRequests_Status", "\"Status\" IN ('Pending', 'Approved', 'Declined', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_BorrowRequests_AspNetUsers_BorrowerId",
                        column: x => x.BorrowerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BorrowRequests_ItemListings_ListingId",
                        column: x => x.ListingId,
                        principalTable: "ItemListings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BorrowRequests_BorrowerId_CreatedAt_Id",
                table: "BorrowRequests",
                columns: new[] { "BorrowerId", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_BorrowRequests_BorrowerId_ListingId_StartDate_EndDate",
                table: "BorrowRequests",
                columns: new[] { "BorrowerId", "ListingId", "StartDate", "EndDate" },
                unique: true,
                filter: "\"Status\" IN ('Pending', 'Approved')");

            migrationBuilder.CreateIndex(
                name: "IX_BorrowRequests_ListingId_Status_StartDate_EndDate",
                table: "BorrowRequests",
                columns: new[] { "ListingId", "Status", "StartDate", "EndDate" });

            // UUID equality needs btree_gist. The exclusion constraint serializes
            // conflicting approvals across concurrent API processes.
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS btree_gist;");
            migrationBuilder.Sql("""
                ALTER TABLE "BorrowRequests"
                ADD CONSTRAINT "EX_BorrowRequests_ApprovedDateRange"
                EXCLUDE USING gist (
                    "ListingId" WITH =,
                    daterange("StartDate", "EndDate", '[)') WITH &&
                ) WHERE ("Status" = 'Approved');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BorrowRequests");
        }
    }
}
