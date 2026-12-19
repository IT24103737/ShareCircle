using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShareCircle.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBorrowReturnConditionReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReturnCondition",
                table: "BorrowingTransactions",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReturnConditionNote",
                table: "BorrowingTransactions",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReturnConditionReportedAt",
                table: "BorrowingTransactions",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReturnCondition",
                table: "BorrowingTransactions");

            migrationBuilder.DropColumn(
                name: "ReturnConditionNote",
                table: "BorrowingTransactions");

            migrationBuilder.DropColumn(
                name: "ReturnConditionReportedAt",
                table: "BorrowingTransactions");
        }
    }
}
