using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoticeBoard.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Advertisements",
                columns: table => new
                {
                    Id = table.Column<string>(type: "Text", nullable: false),
                    Title = table.Column<string>(type: "Text", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "Text", maxLength: 4000, nullable: false),
                    Price = table.Column<double>(type: "Double", nullable: false),
                    Category = table.Column<int>(type: "Int32", nullable: false),
                    AuthorName = table.Column<string>(type: "Text", maxLength: 100, nullable: false),
                    ContactInfo = table.Column<string>(type: "Text", maxLength: 300, nullable: false),
                    EditKeyHash = table.Column<string>(type: "Text", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "Timestamp", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "Timestamp", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Advertisements", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Advertisements_Category_CreatedAt_Id",
                table: "Advertisements",
                columns: new[] { "Category", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Advertisements_CreatedAt_Id",
                table: "Advertisements",
                columns: new[] { "CreatedAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Advertisements");
        }
    }
}
