using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShareCircle.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBorrowerReturnConditionReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BorrowerReturnCondition",
                table: "BorrowingTransactions",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BorrowerReturnConditionNote",
                table: "BorrowingTransactions",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "BorrowerReturnConditionReportedAt",
                table: "BorrowingTransactions",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BorrowerReturnCondition",
                table: "BorrowingTransactions");

            migrationBuilder.DropColumn(
                name: "BorrowerReturnConditionNote",
                table: "BorrowingTransactions");

            migrationBuilder.DropColumn(
                name: "BorrowerReturnConditionReportedAt",
                table: "BorrowingTransactions");
        }
    }
}
