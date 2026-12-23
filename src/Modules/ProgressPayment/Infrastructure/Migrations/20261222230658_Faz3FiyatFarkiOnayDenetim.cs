using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modules.ProgressPayment.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Faz3FiyatFarkiOnayDenetim : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FiyatFarki",
                schema: "progress_payment",
                table: "Sozlesmeler",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FiyatFarkiTeminatOrani",
                schema: "progress_payment",
                table: "Sozlesmeler",
                type: "numeric(5,4)",
                precision: 5,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IsArtisiLimitOrani",
                schema: "progress_payment",
                table: "Sozlesmeler",
                type: "numeric(5,4)",
                precision: 5,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "IsProgrami",
                schema: "progress_payment",
                table: "Sozlesmeler",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OnayAsamalari",
                schema: "progress_payment",
                table: "Sozlesmeler",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "IlkMiktar",
                schema: "progress_payment",
                table: "SozlesmeKalemleri",
                type: "numeric(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "FiyatFarkiTeminatOrani",
                schema: "progress_payment",
                table: "Hakedisler",
                type: "numeric(5,4)",
                precision: 5,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "FiyatFarkiVar",
                schema: "progress_payment",
                table: "Hakedisler",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "GuncelSozlesmeBedeli",
                schema: "progress_payment",
                table: "Hakedisler",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IsArtisiLimitOrani",
                schema: "progress_payment",
                table: "Hakedisler",
                type: "numeric(5,4)",
                precision: 5,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "OnayAsamalari",
                schema: "progress_payment",
                table: "Hakedisler",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "OncekiFiyatFarki",
                schema: "progress_payment",
                table: "Hakedisler",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "TamamlananAsamaSayisi",
                schema: "progress_payment",
                table: "Hakedisler",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "DenetimKayitlari",
                schema: "progress_payment",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sira = table.Column<long>(type: "bigint", nullable: false),
                    Zaman = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    KullaniciId = table.Column<Guid>(type: "uuid", nullable: true),
                    KullaniciAdi = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Islem = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    KayitId = table.Column<Guid>(type: "uuid", nullable: true),
                    Veri = table.Column<string>(type: "text", nullable: false),
                    OncekiHash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    Hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DenetimKayitlari", x => new { x.TenantId, x.Sira });
                });

            migrationBuilder.CreateTable(
                name: "EkDosyalar",
                schema: "progress_payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    HakedisId = table.Column<Guid>(type: "uuid", nullable: false),
                    HakedisKalemiId = table.Column<Guid>(type: "uuid", nullable: true),
                    KesintiId = table.Column<Guid>(type: "uuid", nullable: true),
                    Tur = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Ad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IcerikTuru = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Boyut = table.Column<long>(type: "bigint", nullable: false),
                    DepoAnahtari = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Sha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EkDosyalar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EkDosyalar_Hakedisler_HakedisId",
                        column: x => x.HakedisId,
                        principalSchema: "progress_payment",
                        principalTable: "Hakedisler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EndeksDegerleri",
                schema: "progress_payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kod = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Ay = table.Column<DateOnly>(type: "date", nullable: false),
                    Deger = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EndeksDegerleri", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HakedisFiyatFarklari",
                schema: "progress_payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HakedisId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tur = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    KaynakDonemNo = table.Column<int>(type: "integer", nullable: false),
                    PlanAyi = table.Column<DateOnly>(type: "date", nullable: false),
                    EndeksAyi = table.Column<DateOnly>(type: "date", nullable: false),
                    IsTutari = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DusulenAvans = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Pn = table.Column<decimal>(type: "numeric(12,6)", precision: 12, scale: 6, nullable: false),
                    Tutar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HakedisFiyatFarklari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HakedisFiyatFarklari_Hakedisler_HakedisId",
                        column: x => x.HakedisId,
                        principalSchema: "progress_payment",
                        principalTable: "Hakedisler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HakedisOnayKayitlari",
                schema: "progress_payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HakedisId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sira = table.Column<int>(type: "integer", nullable: false),
                    Islem = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Asama = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    KullaniciId = table.Column<Guid>(type: "uuid", nullable: true),
                    KullaniciAdi = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Tarih = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Not = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HakedisOnayKayitlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HakedisOnayKayitlari_Hakedisler_HakedisId",
                        column: x => x.HakedisId,
                        principalSchema: "progress_payment",
                        principalTable: "Hakedisler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IsDegisiklikleri",
                schema: "progress_payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SozlesmeId = table.Column<Guid>(type: "uuid", nullable: false),
                    No = table.Column<int>(type: "integer", nullable: false),
                    Tarih = table.Column<DateOnly>(type: "date", nullable: false),
                    Gerekce = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Durum = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    KaynakRef = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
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
                    table.PrimaryKey("PK_IsDegisiklikleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IsDegisiklikleri_Sozlesmeler_SozlesmeId",
                        column: x => x.SozlesmeId,
                        principalSchema: "progress_payment",
                        principalTable: "Sozlesmeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MetrajSatirlari",
                schema: "progress_payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HakedisId = table.Column<Guid>(type: "uuid", nullable: false),
                    HakedisKalemiId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sira = table.Column<int>(type: "integer", nullable: false),
                    Aciklama = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Adet = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    En = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    Boy = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    Yukseklik = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    Minha = table.Column<bool>(type: "boolean", nullable: false),
                    Kaynak = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    KaynakRef = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetrajSatirlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MetrajSatirlari_HakedisKalemleri_HakedisKalemiId",
                        column: x => x.HakedisKalemiId,
                        principalSchema: "progress_payment",
                        principalTable: "HakedisKalemleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MetrajSatirlari_Hakedisler_HakedisId",
                        column: x => x.HakedisId,
                        principalSchema: "progress_payment",
                        principalTable: "Hakedisler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IsDegisikligiSatirlari",
                schema: "progress_payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IsDegisikligiId = table.Column<Guid>(type: "uuid", nullable: false),
                    PozNo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Tanim = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Birim = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MiktarFarki = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    BirimFiyat = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IsDegisikligiSatirlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IsDegisikligiSatirlari_IsDegisiklikleri_IsDegisikligiId",
                        column: x => x.IsDegisikligiId,
                        principalSchema: "progress_payment",
                        principalTable: "IsDegisiklikleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DenetimKayitlari_TenantId_KayitId",
                schema: "progress_payment",
                table: "DenetimKayitlari",
                columns: new[] { "TenantId", "KayitId" });

            migrationBuilder.CreateIndex(
                name: "IX_EkDosyalar_HakedisId",
                schema: "progress_payment",
                table: "EkDosyalar",
                column: "HakedisId");

            migrationBuilder.CreateIndex(
                name: "IX_EkDosyalar_TenantId",
                schema: "progress_payment",
                table: "EkDosyalar",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_EndeksDegerleri_TenantId",
                schema: "progress_payment",
                table: "EndeksDegerleri",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_EndeksDegerleri_TenantId_Kod_Ay",
                schema: "progress_payment",
                table: "EndeksDegerleri",
                columns: new[] { "TenantId", "Kod", "Ay" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HakedisFiyatFarklari_HakedisId",
                schema: "progress_payment",
                table: "HakedisFiyatFarklari",
                column: "HakedisId");

            migrationBuilder.CreateIndex(
                name: "IX_HakedisOnayKayitlari_HakedisId_Sira",
                schema: "progress_payment",
                table: "HakedisOnayKayitlari",
                columns: new[] { "HakedisId", "Sira" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IsDegisikligiSatirlari_IsDegisikligiId",
                schema: "progress_payment",
                table: "IsDegisikligiSatirlari",
                column: "IsDegisikligiId");

            migrationBuilder.CreateIndex(
                name: "IX_IsDegisiklikleri_SozlesmeId_No",
                schema: "progress_payment",
                table: "IsDegisiklikleri",
                columns: new[] { "SozlesmeId", "No" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_IsDegisiklikleri_TenantId",
                schema: "progress_payment",
                table: "IsDegisiklikleri",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_IsDegisiklikleri_TenantId_KaynakRef",
                schema: "progress_payment",
                table: "IsDegisiklikleri",
                columns: new[] { "TenantId", "KaynakRef" },
                unique: true,
                filter: "\"IsDeleted\" = false AND \"KaynakRef\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MetrajSatirlari_HakedisId",
                schema: "progress_payment",
                table: "MetrajSatirlari",
                column: "HakedisId");

            migrationBuilder.CreateIndex(
                name: "IX_MetrajSatirlari_HakedisKalemiId",
                schema: "progress_payment",
                table: "MetrajSatirlari",
                column: "HakedisKalemiId");

            // Mevcut kayıtlar eski davranışla sürer: tek aşamalı onay, ilk miktar = sözleşme miktarı, kamu varsayılanları.
            migrationBuilder.Sql("""
                UPDATE progress_payment."Sozlesmeler" SET "OnayAsamalari" = 'ProjeMuduru', "IsProgrami" = '[]';
                UPDATE progress_payment."Hakedisler" SET "OnayAsamalari" = 'ProjeMuduru';
                UPDATE progress_payment."SozlesmeKalemleri" SET "IlkMiktar" = "Miktar";
                UPDATE progress_payment."Sozlesmeler" SET "FiyatFarkiTeminatOrani" = 0.06, "IsArtisiLimitOrani" = 0.20 WHERE "HesapModu" = 'Kamu';
                UPDATE progress_payment."Hakedisler" SET "FiyatFarkiTeminatOrani" = 0.06, "IsArtisiLimitOrani" = 0.20 WHERE "HesapModu" = 'Kamu';

                CREATE FUNCTION progress_payment.denetim_kaydi_degistirilemez() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'Denetim kaydı değiştirilemez ve silinemez.' USING ERRCODE = 'insufficient_privilege';
                END $$;

                CREATE TRIGGER denetim_kaydi_koruma BEFORE UPDATE OR DELETE ON progress_payment."DenetimKayitlari"
                    FOR EACH ROW EXECUTE FUNCTION progress_payment.denetim_kaydi_degistirilemez();
                CREATE TRIGGER denetim_kaydi_truncate_koruma BEFORE TRUNCATE ON progress_payment."DenetimKayitlari"
                    FOR EACH STATEMENT EXECUTE FUNCTION progress_payment.denetim_kaydi_degistirilemez();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DenetimKayitlari",
                schema: "progress_payment");
            migrationBuilder.Sql("DROP FUNCTION progress_payment.denetim_kaydi_degistirilemez();");

            migrationBuilder.DropTable(
                name: "EkDosyalar",
                schema: "progress_payment");

            migrationBuilder.DropTable(
                name: "EndeksDegerleri",
                schema: "progress_payment");

            migrationBuilder.DropTable(
                name: "HakedisFiyatFarklari",
                schema: "progress_payment");

            migrationBuilder.DropTable(
                name: "HakedisOnayKayitlari",
                schema: "progress_payment");

            migrationBuilder.DropTable(
                name: "IsDegisikligiSatirlari",
                schema: "progress_payment");

            migrationBuilder.DropTable(
                name: "MetrajSatirlari",
                schema: "progress_payment");

            migrationBuilder.DropTable(
                name: "IsDegisiklikleri",
                schema: "progress_payment");

            migrationBuilder.DropColumn(
                name: "FiyatFarki",
                schema: "progress_payment",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "FiyatFarkiTeminatOrani",
                schema: "progress_payment",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "IsArtisiLimitOrani",
                schema: "progress_payment",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "IsProgrami",
                schema: "progress_payment",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "OnayAsamalari",
                schema: "progress_payment",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "IlkMiktar",
                schema: "progress_payment",
                table: "SozlesmeKalemleri");

            migrationBuilder.DropColumn(
                name: "FiyatFarkiTeminatOrani",
                schema: "progress_payment",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "FiyatFarkiVar",
                schema: "progress_payment",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "GuncelSozlesmeBedeli",
                schema: "progress_payment",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "IsArtisiLimitOrani",
                schema: "progress_payment",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "OnayAsamalari",
                schema: "progress_payment",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "OncekiFiyatFarki",
                schema: "progress_payment",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "TamamlananAsamaSayisi",
                schema: "progress_payment",
                table: "Hakedisler");
        }
    }
}
