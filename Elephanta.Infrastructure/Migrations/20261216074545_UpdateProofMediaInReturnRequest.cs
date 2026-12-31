using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Elephanta.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261216074545_UpdateProofMediaInReturnRequest : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "ProofMediaUrls",
            table: "ReturnRequestItems",
            newName: "ProofMediaIds");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "ProofMediaIds",
            table: "ReturnRequestItems",
            newName: "ProofMediaUrls");
    }
}
