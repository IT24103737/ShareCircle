using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShareCircle.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBorrowingTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_BorrowRequests_Status",
                table: "BorrowRequests");

            migrationBuilder.CreateTable(
                name: "BorrowingTransactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BorrowRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    ListingId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    BorrowerId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OwnerHandoverConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    BorrowerReceiptConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReturnRequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReturnedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BorrowingTransactions", x => x.Id);
                    table.CheckConstraint("CK_BorrowingTransactions_DateRange", "\"EndDate\" > \"StartDate\"");
                    table.CheckConstraint("CK_BorrowingTransactions_Status", "\"Status\" IN ('Reserved', 'Active', 'ReturnPending', 'Completed', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_BorrowingTransactions_BorrowRequests_BorrowRequestId",
                        column: x => x.BorrowRequestId,
                        principalTable: "BorrowRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_BorrowRequests_Status",
                table: "BorrowRequests",
                sql: "\"Status\" IN ('Pending', 'Approved', 'Declined', 'Cancelled', 'Completed')");

            migrationBuilder.CreateIndex(
                name: "IX_BorrowingTransactions_BorrowRequestId",
                table: "BorrowingTransactions",
                column: "BorrowRequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BorrowingTransactions_ListingId",
                table: "BorrowingTransactions",
                column: "ListingId");

            // Keep reservations approved before this migration available for handover.
            migrationBuilder.Sql("""
                INSERT INTO "BorrowingTransactions"
                    ("Id", "BorrowRequestId", "ListingId", "OwnerId", "BorrowerId",
                     "StartDate", "EndDate", "Status", "CreatedAt", "UpdatedAt")
                SELECT gen_random_uuid(), request."Id", request."ListingId", listing."OwnerId",
                       request."BorrowerId", request."StartDate", request."EndDate",
                       'Reserved', request."UpdatedAt", request."UpdatedAt"
                FROM "BorrowRequests" AS request
                JOIN "ItemListings" AS listing ON listing."Id" = request."ListingId"
                WHERE request."Status" = 'Approved';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BorrowingTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_BorrowRequests_Status",
                table: "BorrowRequests");

            migrationBuilder.AddCheckConstraint(
                name: "CK_BorrowRequests_Status",
                table: "BorrowRequests",
                sql: "\"Status\" IN ('Pending', 'Approved', 'Declined', 'Cancelled')");
        }
    }
}
