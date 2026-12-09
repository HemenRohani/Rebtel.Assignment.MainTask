using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rebtel.Assignment.MainTask.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOptimizedLoanIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Loans_BookId_ReturnedAtUtc",
                table: "Loans");

            migrationBuilder.DropIndex(
                name: "IX_Loans_BorrowedAtUtc",
                table: "Loans");

            migrationBuilder.DropIndex(
                name: "IX_Loans_UserId_BorrowedAtUtc",
                table: "Loans");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_BookId_UserId",
                table: "Loans",
                columns: new[] { "BookId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_Loans_BorrowedAtUtc",
                table: "Loans",
                column: "BorrowedAtUtc")
                .Annotation("SqlServer:Include", new[] { "UserId", "BookId", "ReturnedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Loans_UserId_BookId",
                table: "Loans",
                columns: new[] { "UserId", "BookId" },
                unique: true,
                filter: "[ReturnedAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_UserId_BorrowedAtUtc",
                table: "Loans",
                columns: new[] { "UserId", "BorrowedAtUtc" })
                .Annotation("SqlServer:Include", new[] { "BookId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Loans_BookId_UserId",
                table: "Loans");

            migrationBuilder.DropIndex(
                name: "IX_Loans_BorrowedAtUtc",
                table: "Loans");

            migrationBuilder.DropIndex(
                name: "IX_Loans_UserId_BookId",
                table: "Loans");

            migrationBuilder.DropIndex(
                name: "IX_Loans_UserId_BorrowedAtUtc",
                table: "Loans");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_BookId_ReturnedAtUtc",
                table: "Loans",
                columns: new[] { "BookId", "ReturnedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Loans_BorrowedAtUtc",
                table: "Loans",
                column: "BorrowedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_UserId_BorrowedAtUtc",
                table: "Loans",
                columns: new[] { "UserId", "BorrowedAtUtc" });
        }
    }
}
