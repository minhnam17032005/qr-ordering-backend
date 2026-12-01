using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QROrdering.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationManagerToRestaurant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "NotificationManagerUserId",
                table: "Restaurants",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Restaurants_NotificationManagerUserId",
                table: "Restaurants",
                column: "NotificationManagerUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Restaurants_Users_NotificationManagerUserId",
                table: "Restaurants",
                column: "NotificationManagerUserId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Restaurants_Users_NotificationManagerUserId",
                table: "Restaurants");

            migrationBuilder.DropIndex(
                name: "IX_Restaurants_NotificationManagerUserId",
                table: "Restaurants");

            migrationBuilder.DropColumn(
                name: "NotificationManagerUserId",
                table: "Restaurants");
        }
    }
}
