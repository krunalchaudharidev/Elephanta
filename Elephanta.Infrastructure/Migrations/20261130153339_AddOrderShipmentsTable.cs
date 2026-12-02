using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Elephanta.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderShipmentsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrderShipments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ShiprocketOrderId = table.Column<long>(type: "bigint", nullable: true),
                    ShipmentId = table.Column<long>(type: "bigint", nullable: true),
                    AwbCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CourierCompanyId = table.Column<int>(type: "integer", nullable: true),
                    CourierName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    PickupLocation = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    WeightKg = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    LengthCm = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    BreadthCm = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    HeightCm = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    ShipmentStatus = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsPickupScheduled = table.Column<bool>(type: "boolean", nullable: false),
                    PickupScheduledDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EstimatedDeliveryDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeliveredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LabelUrl = table.Column<string>(type: "text", nullable: true),
                    InvoiceUrl = table.Column<string>(type: "text", nullable: true),
                    ManifestUrl = table.Column<string>(type: "text", nullable: true),
                    TrackingUrl = table.Column<string>(type: "text", nullable: true),
                    LastWebhookPayload = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderShipments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderShipments_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrderShipments_AwbCode",
                table: "OrderShipments",
                column: "AwbCode");

            migrationBuilder.CreateIndex(
                name: "IX_OrderShipments_OrderId",
                table: "OrderShipments",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderShipments_ShipmentId",
                table: "OrderShipments",
                column: "ShipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderShipments_ShiprocketOrderId",
                table: "OrderShipments",
                column: "ShiprocketOrderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderShipments");
        }
    }
}
