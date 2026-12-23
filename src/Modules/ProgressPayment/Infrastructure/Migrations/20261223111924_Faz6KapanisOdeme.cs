using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modules.ProgressPayment.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Faz6KapanisOdeme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Adres",
                schema: "progress_payment",
                table: "Taseronlar",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Il",
                schema: "progress_payment",
                table: "Taseronlar",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Ilce",
                schema: "progress_payment",
                table: "Taseronlar",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VergiDairesi",
                schema: "progress_payment",
                table: "Taseronlar",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "GeciciKabulIadeOrani",
                schema: "progress_payment",
                table: "Sozlesmeler",
                type: "numeric(5,4)",
                precision: 5,
                scale: 4,
                nullable: false,
                defaultValue: 0.5m);

            migrationBuilder.AddColumn<DateOnly>(
                name: "GeciciKabulTarihi",
                schema: "progress_payment",
                table: "Sozlesmeler",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "KesinHesapOnayTarihi",
                schema: "progress_payment",
                table: "Sozlesmeler",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "KesinKabulTarihi",
                schema: "progress_payment",
                table: "Sozlesmeler",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OdemeBelgeleri",
                schema: "progress_payment",
                table: "Sozlesmeler",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "Fatura,SgkBildirgesi,UcretBordrosu");

            migrationBuilder.AddColumn<int>(
                name: "OdemeVadeGun",
                schema: "progress_payment",
                table: "Sozlesmeler",
                type: "integer",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<DateOnly>(
                name: "SgkIlisiksizlikTarihi",
                schema: "progress_payment",
                table: "Sozlesmeler",
                type: "date",
                nullable: true);

            // Var olan sözleşmeler, yeni sözleşmenin aldığı varsayılanları alır (OdemeKosullari.Varsayilan).
            migrationBuilder.Sql("""
                UPDATE progress_payment."Sozlesmeler"
                SET "OdemeVadeGun" = 15, "OdemeBelgeleri" = 'Fatura,SgkBorcuYoktur,VergiBorcuYoktur'
                WHERE "HesapModu" = 'Kamu';
                """);

            migrationBuilder.AddColumn<bool>(
                name: "Kesin",
                schema: "progress_payment",
                table: "Hakedisler",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "TeminatKesilmez",
                schema: "progress_payment",
                table: "Hakedisler",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "OdemeTakipleri",
                schema: "progress_payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HakedisId = table.Column<Guid>(type: "uuid", nullable: false),
                    FaturaNo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    FaturaTarihi = table.Column<DateOnly>(type: "date", nullable: true),
                    TahakkukTarihi = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Belgeler = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OdemeTakipleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OdemeTakipleri_Hakedisler_HakedisId",
                        column: x => x.HakedisId,
                        principalSchema: "progress_payment",
                        principalTable: "Hakedisler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TeminatIadeleri",
                schema: "progress_payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SozlesmeId = table.Column<Guid>(type: "uuid", nullable: false),
                    No = table.Column<int>(type: "integer", nullable: false),
                    Tur = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Tutar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Tarih = table.Column<DateOnly>(type: "date", nullable: false),
                    Aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_TeminatIadeleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TeminatIadeleri_Sozlesmeler_SozlesmeId",
                        column: x => x.SozlesmeId,
                        principalSchema: "progress_payment",
                        principalTable: "Sozlesmeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Odemeler",
                schema: "progress_payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OdemeTakibiId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sira = table.Column<int>(type: "integer", nullable: false),
                    Tarih = table.Column<DateOnly>(type: "date", nullable: false),
                    Tutar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Odemeler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Odemeler_OdemeTakipleri_OdemeTakibiId",
                        column: x => x.OdemeTakibiId,
                        principalSchema: "progress_payment",
                        principalTable: "OdemeTakipleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Odemeler_OdemeTakibiId_Sira",
                schema: "progress_payment",
                table: "Odemeler",
                columns: new[] { "OdemeTakibiId", "Sira" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OdemeTakipleri_HakedisId",
                schema: "progress_payment",
                table: "OdemeTakipleri",
                column: "HakedisId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OdemeTakipleri_TenantId",
                schema: "progress_payment",
                table: "OdemeTakipleri",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TeminatIadeleri_SozlesmeId_No",
                schema: "progress_payment",
                table: "TeminatIadeleri",
                columns: new[] { "SozlesmeId", "No" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_TeminatIadeleri_TenantId",
                schema: "progress_payment",
                table: "TeminatIadeleri",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Odemeler",
                schema: "progress_payment");

            migrationBuilder.DropTable(
                name: "TeminatIadeleri",
                schema: "progress_payment");

            migrationBuilder.DropTable(
                name: "OdemeTakipleri",
                schema: "progress_payment");

            migrationBuilder.DropColumn(
                name: "Adres",
                schema: "progress_payment",
                table: "Taseronlar");

            migrationBuilder.DropColumn(
                name: "Il",
                schema: "progress_payment",
                table: "Taseronlar");

            migrationBuilder.DropColumn(
                name: "Ilce",
                schema: "progress_payment",
                table: "Taseronlar");

            migrationBuilder.DropColumn(
                name: "VergiDairesi",
                schema: "progress_payment",
                table: "Taseronlar");

            migrationBuilder.DropColumn(
                name: "GeciciKabulIadeOrani",
                schema: "progress_payment",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "GeciciKabulTarihi",
                schema: "progress_payment",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "KesinHesapOnayTarihi",
                schema: "progress_payment",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "KesinKabulTarihi",
                schema: "progress_payment",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "OdemeBelgeleri",
                schema: "progress_payment",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "OdemeVadeGun",
                schema: "progress_payment",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "SgkIlisiksizlikTarihi",
                schema: "progress_payment",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "Kesin",
                schema: "progress_payment",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "TeminatKesilmez",
                schema: "progress_payment",
                table: "Hakedisler");
        }
    }
}
