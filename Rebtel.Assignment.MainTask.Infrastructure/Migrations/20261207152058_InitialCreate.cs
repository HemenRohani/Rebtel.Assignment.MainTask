using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rebtel.Assignment.MainTask.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261207152058_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Books",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Author = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Isbn = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                PageCount = table.Column<int>(type: "int", nullable: false),
                TotalCopies = table.Column<int>(type: "int", nullable: false),
                AvailableCopies = table.Column<int>(type: "int", nullable: false),
                PublishedYear = table.Column<int>(type: "int", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Books", x => x.Id);
                table.CheckConstraint("CK_Books_AvailableCopies_Range", "[AvailableCopies] >= 0 AND [AvailableCopies] <= [TotalCopies]");
                table.CheckConstraint("CK_Books_PageCount_Positive", "[PageCount] > 0");
                table.CheckConstraint("CK_Books_TotalCopies_Positive", "[TotalCopies] >= 1");
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Loans",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BookId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BorrowedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                DueDateUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                ReturnedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Loans", x => x.Id);
                table.ForeignKey(
                    name: "FK_Loans_Books_BookId",
                    column: x => x.BookId,
                    principalTable: "Books",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Loans_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Books_Isbn",
            table: "Books",
            column: "Isbn",
            unique: true);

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

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Loans");

        migrationBuilder.DropTable(
            name: "Books");

        migrationBuilder.DropTable(
            name: "Users");
    }
}
