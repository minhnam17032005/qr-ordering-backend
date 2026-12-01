using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QROrdering.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateOrderHistories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderHistories_Orders_RestaurantId_OrderId",
                table: "OrderHistories");

            migrationBuilder.DropIndex(
                name: "IX_OrderItemHistories_ProductId",
                table: "OrderItemHistories");

            migrationBuilder.DropIndex(
                name: "IX_OrderHistories_OrderId",
                table: "OrderHistories");

            migrationBuilder.DropIndex(
                name: "IX_OrderHistories_RestaurantId_CreatedAt",
                table: "OrderHistories");

            migrationBuilder.DropIndex(
                name: "IX_OrderHistories_RestaurantId_OrderId",
                table: "OrderHistories");

            migrationBuilder.DropColumn(
                name: "PaymentMethod",
                table: "OrderHistories");

            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "OrderItemHistories",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "OrderCode",
                table: "OrderHistories",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "OrderHistories",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OrderCreatedAt",
                table: "OrderHistories",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateIndex(
                name: "IX_OrderHistories_RestaurantId_OrderCreatedAt",
                table: "OrderHistories",
                columns: new[] { "RestaurantId", "OrderCreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderHistories_RestaurantId_OrderId",
                table: "OrderHistories",
                columns: new[] { "RestaurantId", "OrderId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OrderHistories_RestaurantId_OrderCreatedAt",
                table: "OrderHistories");

            migrationBuilder.DropIndex(
                name: "IX_OrderHistories_RestaurantId_OrderId",
                table: "OrderHistories");

            migrationBuilder.DropColumn(
                name: "Note",
                table: "OrderItemHistories");

            migrationBuilder.DropColumn(
                name: "Note",
                table: "OrderHistories");

            migrationBuilder.DropColumn(
                name: "OrderCreatedAt",
                table: "OrderHistories");

            migrationBuilder.AlterColumn<string>(
                name: "OrderCode",
                table: "OrderHistories",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "PaymentMethod",
                table: "OrderHistories",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_OrderItemHistories_ProductId",
                table: "OrderItemHistories",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderHistories_OrderId",
                table: "OrderHistories",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderHistories_RestaurantId_CreatedAt",
                table: "OrderHistories",
                columns: new[] { "RestaurantId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderHistories_RestaurantId_OrderId",
                table: "OrderHistories",
                columns: new[] { "RestaurantId", "OrderId" });

            migrationBuilder.AddForeignKey(
                name: "FK_OrderHistories_Orders_RestaurantId_OrderId",
                table: "OrderHistories",
                columns: new[] { "RestaurantId", "OrderId" },
                principalTable: "Orders",
                principalColumns: new[] { "RestaurantId", "Id" });
        }
    }
}
