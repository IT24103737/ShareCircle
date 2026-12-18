using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShareCircle.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TrackCommunityOffers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CommunityOffers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    ListingId = table.Column<Guid>(type: "uuid", nullable: false),
                    OffererId = table.Column<Guid>(type: "uuid", nullable: false),
                    ThreadId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    WithdrawnAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityOffers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommunityOffers_AspNetUsers_OffererId",
                        column: x => x.OffererId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommunityOffers_CommunityItemRequests_RequestId",
                        column: x => x.RequestId,
                        principalTable: "CommunityItemRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommunityOffers_ItemListings_ListingId",
                        column: x => x.ListingId,
                        principalTable: "ItemListings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommunityOffers_MessageThreads_ThreadId",
                        column: x => x.ThreadId,
                        principalTable: "MessageThreads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityOffers_ListingId",
                table: "CommunityOffers",
                column: "ListingId",
                unique: true,
                filter: "\"WithdrawnAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityOffers_OffererId_CreatedAt",
                table: "CommunityOffers",
                columns: new[] { "OffererId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityOffers_RequestId_CreatedAt",
                table: "CommunityOffers",
                columns: new[] { "RequestId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityOffers_ThreadId",
                table: "CommunityOffers",
                column: "ThreadId");

            // Import still-open offers sent before offers had their own table.
            // The old flow used a fixed message prefix and a listing-backed thread.
            migrationBuilder.Sql("""
                WITH matches AS (
                    SELECT DISTINCT ON (thread."ListingId")
                        request."Id" AS "RequestId",
                        thread."ListingId", thread."OwnerId" AS "OffererId",
                        thread."Id" AS "ThreadId", message."CreatedAt"
                    FROM "DirectMessages" AS message
                    JOIN "MessageThreads" AS thread ON thread."Id" = message."ThreadId"
                    JOIN "CommunityItemRequests" AS request ON request."RequesterId" = thread."ParticipantId"
                    WHERE NOT request."IsClosed"
                      AND message."SenderId" = thread."OwnerId"
                      AND starts_with(message."Body",
                          'About your community request ''' || request."Title" || ''': ')
                    ORDER BY thread."ListingId", message."CreatedAt" DESC, request."Id"
                )
                INSERT INTO "CommunityOffers"
                    ("Id", "RequestId", "ListingId", "OffererId", "ThreadId", "CreatedAt")
                SELECT gen_random_uuid(), "RequestId", "ListingId", "OffererId", "ThreadId", "CreatedAt"
                FROM matches;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CommunityOffers");
        }
    }
}
