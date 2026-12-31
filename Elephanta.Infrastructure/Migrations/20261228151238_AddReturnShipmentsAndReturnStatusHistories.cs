using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Elephanta.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261228151238_AddReturnShipmentsAndReturnStatusHistories : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ReturnShipments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ReturnRequestId = table.Column<Guid>(type: "uuid", nullable: false),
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
                Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                LastWebhookPayload = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReturnShipments", x => x.Id);
                table.ForeignKey(
                    name: "FK_ReturnShipments_ReturnRequests_ReturnRequestId",
                    column: x => x.ReturnRequestId,
                    principalTable: "ReturnRequests",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ReturnStatusHistories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ReturnRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                PreviousStatus = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                NewStatus = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReturnStatusHistories", x => x.Id);
                table.ForeignKey(
                    name: "FK_ReturnStatusHistories_ReturnRequests_ReturnRequestId",
                    column: x => x.ReturnRequestId,
                    principalTable: "ReturnRequests",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ReturnStatusHistories_Users_ChangedByUserId",
                    column: x => x.ChangedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ReturnShipments_AwbCode",
            table: "ReturnShipments",
            column: "AwbCode");

        migrationBuilder.CreateIndex(
            name: "IX_ReturnShipments_ReturnRequestId",
            table: "ReturnShipments",
            column: "ReturnRequestId");

        migrationBuilder.CreateIndex(
            name: "IX_ReturnShipments_ShipmentId",
            table: "ReturnShipments",
            column: "ShipmentId");

        migrationBuilder.CreateIndex(
            name: "IX_ReturnShipments_ShiprocketOrderId",
            table: "ReturnShipments",
            column: "ShiprocketOrderId");

        migrationBuilder.CreateIndex(
            name: "IX_ReturnStatusHistories_ChangedByUserId",
            table: "ReturnStatusHistories",
            column: "ChangedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_ReturnStatusHistories_ReturnRequestId_CreatedAt",
            table: "ReturnStatusHistories",
            columns: new[] { "ReturnRequestId", "CreatedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ReturnShipments");

        migrationBuilder.DropTable(
            name: "ReturnStatusHistories");
    }
}
