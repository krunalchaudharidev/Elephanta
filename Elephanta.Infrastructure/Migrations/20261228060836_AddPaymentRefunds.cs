using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Elephanta.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261228060836_AddPaymentRefunds : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PaymentRefunds",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                ProviderRefundId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Amount = table.Column<long>(type: "bigint", nullable: false),
                BaseAmount = table.Column<long>(type: "bigint", nullable: true),
                Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                Receipt = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                AcquirerArn = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                ProviderCreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                BatchId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                SpeedProcessed = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                SpeedRequested = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                Notes = table.Column<string>(type: "jsonb", nullable: true),
                FailureReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PaymentRefunds", x => x.Id);
                table.ForeignKey(
                    name: "FK_PaymentRefunds_Payments_PaymentId",
                    column: x => x.PaymentId,
                    principalTable: "Payments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PaymentRefunds_PaymentId",
            table: "PaymentRefunds",
            column: "PaymentId");

        migrationBuilder.CreateIndex(
            name: "IX_PaymentRefunds_ProviderRefundId",
            table: "PaymentRefunds",
            column: "ProviderRefundId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PaymentRefunds");
    }
}
