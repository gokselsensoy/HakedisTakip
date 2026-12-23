using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modules.Catalog.Migrations
{
    /// <inheritdoc />
    public partial class MeasurementRuleProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MeasurementRuleProfiles",
                schema: "catalog",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Source = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsVerified = table.Column<bool>(type: "boolean", nullable: false),
                    WallOpeningThreshold = table.Column<decimal>(type: "numeric(9,3)", precision: 9, scale: 3, nullable: false),
                    DeductFormworkContact = table.Column<bool>(type: "boolean", nullable: false),
                    DeviationTolerancePercent = table.Column<decimal>(type: "numeric(9,3)", precision: 9, scale: 3, nullable: false),
                    RebarFooting = table.Column<decimal>(type: "numeric(9,3)", precision: 9, scale: 3, nullable: false),
                    RebarColumn = table.Column<decimal>(type: "numeric(9,3)", precision: 9, scale: 3, nullable: false),
                    RebarBeam = table.Column<decimal>(type: "numeric(9,3)", precision: 9, scale: 3, nullable: false),
                    RebarSlab = table.Column<decimal>(type: "numeric(9,3)", precision: 9, scale: 3, nullable: false),
                    RebarWall = table.Column<decimal>(type: "numeric(9,3)", precision: 9, scale: 3, nullable: false),
                    RebarOther = table.Column<decimal>(type: "numeric(9,3)", precision: 9, scale: 3, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MeasurementRuleProfiles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MeasurementRuleProfiles_TenantId",
                schema: "catalog",
                table: "MeasurementRuleProfiles",
                column: "TenantId",
                unique: true,
                filter: "\"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MeasurementRuleProfiles",
                schema: "catalog");
        }
    }
}
