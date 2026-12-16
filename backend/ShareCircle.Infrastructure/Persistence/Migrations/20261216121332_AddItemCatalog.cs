using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ShareCircle.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddItemCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ItemCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ItemListings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Condition = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    ListingType = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemListings", x => x.Id);
                    table.CheckConstraint("CK_ItemListings_Condition", "\"Condition\" IN ('New', 'LikeNew', 'Good', 'Fair', 'Poor')");
                    table.CheckConstraint("CK_ItemListings_ListingType", "\"ListingType\" IN ('Borrow', 'Donate', 'Exchange')");
                    table.CheckConstraint("CK_ItemListings_Status", "\"Status\" IN ('Available', 'Unavailable', 'Archived')");
                    table.ForeignKey(
                        name: "FK_ItemListings_AspNetUsers_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ItemListings_ItemCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "ItemCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ItemCategories",
                columns: new[] { "Id", "Description", "IsActive", "Name" },
                values: new object[,]
                {
                    { new Guid("04cfabed-3357-4edf-9d2c-863f8b725201"), "Hand tools, power tools, and project equipment.", true, "Tools & DIY" },
                    { new Guid("04cfabed-3357-4edf-9d2c-863f8b725202"), "Household goods, kitchen items, and gardening supplies.", true, "Home & Garden" },
                    { new Guid("04cfabed-3357-4edf-9d2c-863f8b725203"), "Devices, small appliances, and accessories.", true, "Electronics" },
                    { new Guid("04cfabed-3357-4edf-9d2c-863f8b725204"), "Sports gear, camping equipment, and outdoor items.", true, "Sports & Outdoors" },
                    { new Guid("04cfabed-3357-4edf-9d2c-863f8b725205"), "Books, school supplies, and learning materials.", true, "Books & Learning" },
                    { new Guid("04cfabed-3357-4edf-9d2c-863f8b725206"), "Clothing, shoes, and accessories.", true, "Clothing & Accessories" },
                    { new Guid("04cfabed-3357-4edf-9d2c-863f8b725207"), "Children's toys, games, and baby items.", true, "Kids & Baby" },
                    { new Guid("04cfabed-3357-4edf-9d2c-863f8b725208"), "Items outside the other categories.", true, "Other" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ItemCategories_Name",
                table: "ItemCategories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ItemListings_CategoryId_Status",
                table: "ItemListings",
                columns: new[] { "CategoryId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ItemListings_CreatedAt_Id",
                table: "ItemListings",
                columns: new[] { "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ItemListings_OwnerId_CreatedAt_Id",
                table: "ItemListings",
                columns: new[] { "OwnerId", "CreatedAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ItemListings");

            migrationBuilder.DropTable(
                name: "ItemCategories");
        }
    }
}
