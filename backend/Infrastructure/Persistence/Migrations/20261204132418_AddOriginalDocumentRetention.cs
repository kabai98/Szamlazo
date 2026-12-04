using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Szamlazo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOriginalDocumentRetention : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "StoredDocumentId",
                table: "Expenses",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "KeepOriginalFiles",
                table: "AccountSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "StoredDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UploaderId = table.Column<string>(type: "TEXT", nullable: false),
                    OriginalName = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    Extension = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    ContentType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    SizeBytes = table.Column<long>(type: "INTEGER", nullable: false),
                    Source = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "TEXT", nullable: true),
                    State = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoredDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StoredDocuments_AspNetUsers_UploaderId",
                        column: x => x.UploaderId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StoredDocuments_Households_HouseholdId",
                        column: x => x.HouseholdId,
                        principalTable: "Households",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_StoredDocumentId",
                table: "Expenses",
                column: "StoredDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_StoredDocuments_HouseholdId",
                table: "StoredDocuments",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_StoredDocuments_State_ExpiresAtUtc",
                table: "StoredDocuments",
                columns: new[] { "State", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StoredDocuments_UploaderId_CreatedAtUtc",
                table: "StoredDocuments",
                columns: new[] { "UploaderId", "CreatedAtUtc" });

            migrationBuilder.AddForeignKey(
                name: "FK_Expenses_StoredDocuments_StoredDocumentId",
                table: "Expenses",
                column: "StoredDocumentId",
                principalTable: "StoredDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Expenses_StoredDocuments_StoredDocumentId",
                table: "Expenses");

            migrationBuilder.DropTable(
                name: "StoredDocuments");

            migrationBuilder.DropIndex(
                name: "IX_Expenses_StoredDocumentId",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "StoredDocumentId",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "KeepOriginalFiles",
                table: "AccountSettings");
        }
    }
}
