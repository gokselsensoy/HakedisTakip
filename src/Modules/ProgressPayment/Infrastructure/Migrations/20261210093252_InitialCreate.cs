using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modules.ProgressPayment.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Projeler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Ad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Konum = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    BaslangicTarihi = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projeler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Taseronlar",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Unvan = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    VergiNo = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    YetkiliKisi = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Telefon = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Eposta = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Taseronlar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sozlesmeler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjeId = table.Column<Guid>(type: "uuid", nullable: false),
                    TaseronId = table.Column<Guid>(type: "uuid", nullable: false),
                    SozlesmeNo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Konu = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    SozlesmeTarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    Durum = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TeminatOrani = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    KdvOrani = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    KdvTevkifatOrani = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sozlesmeler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sozlesmeler_Projeler_ProjeId",
                        column: x => x.ProjeId,
                        principalTable: "Projeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sozlesmeler_Taseronlar_TaseronId",
                        column: x => x.TaseronId,
                        principalTable: "Taseronlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Hakedisler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SozlesmeId = table.Column<Guid>(type: "uuid", nullable: false),
                    DonemNo = table.Column<int>(type: "integer", nullable: false),
                    DonemBaslangic = table.Column<DateOnly>(type: "date", nullable: false),
                    DonemBitis = table.Column<DateOnly>(type: "date", nullable: false),
                    Durum = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TeminatOrani = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    KdvOrani = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    KdvTevkifatOrani = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    OnaylanmaTarihi = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RedNotu = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hakedisler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Hakedisler_Sozlesmeler_SozlesmeId",
                        column: x => x.SozlesmeId,
                        principalTable: "Sozlesmeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SozlesmeKalemleri",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SozlesmeId = table.Column<Guid>(type: "uuid", nullable: false),
                    PozNo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Tanim = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Birim = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Miktar = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    BirimFiyat = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SozlesmeKalemleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SozlesmeKalemleri_Sozlesmeler_SozlesmeId",
                        column: x => x.SozlesmeId,
                        principalTable: "Sozlesmeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HakedisKalemleri",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HakedisId = table.Column<Guid>(type: "uuid", nullable: false),
                    SozlesmeKalemiId = table.Column<Guid>(type: "uuid", nullable: false),
                    PozNo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Tanim = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Birim = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    BirimFiyat = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    SozlesmeMiktari = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    OncekiKumulatifMiktar = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    KumulatifMiktar = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HakedisKalemleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HakedisKalemleri_Hakedisler_HakedisId",
                        column: x => x.HakedisId,
                        principalTable: "Hakedisler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HakedisKesintileri",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HakedisId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tur = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Tutar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HakedisKesintileri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HakedisKesintileri_Hakedisler_HakedisId",
                        column: x => x.HakedisId,
                        principalTable: "Hakedisler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HakedisKalemleri_HakedisId_SozlesmeKalemiId",
                table: "HakedisKalemleri",
                columns: new[] { "HakedisId", "SozlesmeKalemiId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HakedisKesintileri_HakedisId",
                table: "HakedisKesintileri",
                column: "HakedisId");

            migrationBuilder.CreateIndex(
                name: "IX_Hakedisler_SozlesmeId_DonemNo",
                table: "Hakedisler",
                columns: new[] { "SozlesmeId", "DonemNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Projeler_Kod",
                table: "Projeler",
                column: "Kod",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_SozlesmeKalemleri_SozlesmeId_PozNo",
                table: "SozlesmeKalemleri",
                columns: new[] { "SozlesmeId", "PozNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sozlesmeler_ProjeId_SozlesmeNo",
                table: "Sozlesmeler",
                columns: new[] { "ProjeId", "SozlesmeNo" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Sozlesmeler_TaseronId",
                table: "Sozlesmeler",
                column: "TaseronId");

            migrationBuilder.CreateIndex(
                name: "IX_Taseronlar_VergiNo",
                table: "Taseronlar",
                column: "VergiNo",
                unique: true,
                filter: "\"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HakedisKalemleri");

            migrationBuilder.DropTable(
                name: "HakedisKesintileri");

            migrationBuilder.DropTable(
                name: "SozlesmeKalemleri");

            migrationBuilder.DropTable(
                name: "Hakedisler");

            migrationBuilder.DropTable(
                name: "Sozlesmeler");

            migrationBuilder.DropTable(
                name: "Projeler");

            migrationBuilder.DropTable(
                name: "Taseronlar");
        }
    }
}
