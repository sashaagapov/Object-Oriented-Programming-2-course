using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPartsWarehouse.Migrations
{
    /// <inheritdoc />
    public partial class AddNoticeResolvingOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ResolvingPurchaseOrderId",
                table: "CriticalStockNotices",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CriticalStockNotices_ResolvingPurchaseOrderId",
                table: "CriticalStockNotices",
                column: "ResolvingPurchaseOrderId");

            migrationBuilder.AddForeignKey(
                name: "FK_CriticalStockNotices_PurchaseOrders_ResolvingPurchaseOrderId",
                table: "CriticalStockNotices",
                column: "ResolvingPurchaseOrderId",
                principalTable: "PurchaseOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CriticalStockNotices_PurchaseOrders_ResolvingPurchaseOrderId",
                table: "CriticalStockNotices");

            migrationBuilder.DropIndex(
                name: "IX_CriticalStockNotices_ResolvingPurchaseOrderId",
                table: "CriticalStockNotices");

            migrationBuilder.DropColumn(
                name: "ResolvingPurchaseOrderId",
                table: "CriticalStockNotices");
        }
    }
}
