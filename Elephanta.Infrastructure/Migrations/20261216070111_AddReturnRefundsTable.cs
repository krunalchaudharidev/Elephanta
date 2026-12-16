using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Elephanta.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261216070111_AddReturnRefundsTable : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ReturnRequests",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ReturnNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                TotalRefundAmount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                RefundMethod = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                CustomerUpiId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                ShiprocketReturnOrderId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                ShiprocketReverseAwb = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                RazorpayRefundId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                AdminNotes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReturnRequests", x => x.Id);
                table.ForeignKey(
                    name: "FK_ReturnRequests_Orders_OrderId",
                    column: x => x.OrderId,
                    principalTable: "Orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ReturnRequestItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ReturnRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                OrderItemId = table.Column<Guid>(type: "uuid", nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false),
                Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                CustomerComments = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                ProofMediaUrls = table.Column<string>(type: "jsonb", nullable: false),
                ItemStatus = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                RefundAmount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                RejectionOrQcReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReturnRequestItems", x => x.Id);
                table.CheckConstraint("CK_ReturnRequestItems_Quantity_Positive", "\"Quantity\" > 0");
                table.ForeignKey(
                    name: "FK_ReturnRequestItems_OrderItems_OrderItemId",
                    column: x => x.OrderItemId,
                    principalTable: "OrderItems",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ReturnRequestItems_ReturnRequests_ReturnRequestId",
                    column: x => x.ReturnRequestId,
                    principalTable: "ReturnRequests",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ReturnRequestItems_OrderItemId",
            table: "ReturnRequestItems",
            column: "OrderItemId");

        migrationBuilder.CreateIndex(
            name: "IX_ReturnRequestItems_ReturnRequestId",
            table: "ReturnRequestItems",
            column: "ReturnRequestId");

        migrationBuilder.CreateIndex(
            name: "IX_ReturnRequests_OrderId",
            table: "ReturnRequests",
            column: "OrderId");

        migrationBuilder.CreateIndex(
            name: "IX_ReturnRequests_ReturnNumber",
            table: "ReturnRequests",
            column: "ReturnNumber",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ReturnRequestItems");

        migrationBuilder.DropTable(
            name: "ReturnRequests");
    }
}
