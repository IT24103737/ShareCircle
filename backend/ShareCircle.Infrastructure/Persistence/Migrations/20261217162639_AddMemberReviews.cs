using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShareCircle.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMemberReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MemberReviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewedUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionType = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    TransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Rating = table.Column<byte>(type: "smallint", nullable: false),
                    Comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberReviews", x => x.Id);
                    table.CheckConstraint("CK_MemberReviews_DifferentMembers", "\"ReviewerId\" <> \"ReviewedUserId\"");
                    table.CheckConstraint("CK_MemberReviews_Rating", "\"Rating\" BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_MemberReviews_TransactionType", "\"TransactionType\" IN ('Borrowing', 'Donation', 'Exchange')");
                    table.ForeignKey(
                        name: "FK_MemberReviews_AspNetUsers_ReviewedUserId",
                        column: x => x.ReviewedUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberReviews_AspNetUsers_ReviewerId",
                        column: x => x.ReviewerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MemberReviews_ReviewedUserId_CreatedAt_Id",
                table: "MemberReviews",
                columns: new[] { "ReviewedUserId", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_MemberReviews_ReviewerId",
                table: "MemberReviews",
                column: "ReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberReviews_TransactionType_TransactionId_ReviewerId",
                table: "MemberReviews",
                columns: new[] { "TransactionType", "TransactionId", "ReviewerId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MemberReviews");
        }
    }
}
