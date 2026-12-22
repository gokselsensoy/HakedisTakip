using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modules.ProgressPayment.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Faz1HesapProfili : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AliciTuru",
                table: "Sozlesmeler",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "BelirlenmisAlici");

            migrationBuilder.AddColumn<decimal>(
                name: "AvansMahsupKatsayisi",
                table: "Sozlesmeler",
                type: "numeric(4,2)",
                precision: 4,
                scale: 2,
                nullable: false,
                defaultValue: 1.5m);

            migrationBuilder.AddColumn<decimal>(
                name: "AvansTutari",
                table: "Sozlesmeler",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DamgaVergisiOrani",
                table: "Sozlesmeler",
                type: "numeric(7,6)",
                precision: 7,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "GecikmeCezasiTavanOrani",
                table: "Sozlesmeler",
                type: "numeric(5,4)",
                precision: 5,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "GunlukGecikmeCezasiOrani",
                table: "Sozlesmeler",
                type: "numeric(7,6)",
                precision: 7,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HesapModu",
                table: "Sozlesmeler",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Ozel");

            migrationBuilder.AddColumn<decimal>(
                name: "StopajOrani",
                table: "Sozlesmeler",
                type: "numeric(5,4)",
                precision: 5,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TevkifatEsigiKdvDahil",
                table: "Sozlesmeler",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 5000000m);

            migrationBuilder.AddColumn<string>(
                name: "TevkifatKodu",
                table: "Sozlesmeler",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "601");

            migrationBuilder.AddColumn<string>(
                name: "AliciTuru",
                table: "Hakedisler",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "BelirlenmisAlici");

            migrationBuilder.AddColumn<decimal>(
                name: "AvansMahsupKatsayisi",
                table: "Hakedisler",
                type: "numeric(4,2)",
                precision: 4,
                scale: 2,
                nullable: false,
                defaultValue: 1.5m);

            migrationBuilder.AddColumn<decimal>(
                name: "AvansTutari",
                table: "Hakedisler",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DamgaVergisiOrani",
                table: "Hakedisler",
                type: "numeric(7,6)",
                precision: 7,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "GecikmeCezasiTavanOrani",
                table: "Hakedisler",
                type: "numeric(5,4)",
                precision: 5,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "GecikmeGunu",
                table: "Hakedisler",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "GunlukGecikmeCezasiOrani",
                table: "Hakedisler",
                type: "numeric(7,6)",
                precision: 7,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HesapModu",
                table: "Hakedisler",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Ozel");

            migrationBuilder.AddColumn<decimal>(
                name: "IlkSozlesmeBedeli",
                table: "Hakedisler",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "OncekiGecikmeGunu",
                table: "Hakedisler",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "StopajOrani",
                table: "Hakedisler",
                type: "numeric(5,4)",
                precision: 5,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TevkifatEsigiKdvDahil",
                table: "Hakedisler",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 5000000m);

            migrationBuilder.AddColumn<string>(
                name: "TevkifatKodu",
                table: "Hakedisler",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "601");

            // Faz 1 öncesi hakedişler: eski davranış "tevkifat her zaman" olduğu için alıcı türü BelirlenmisAlici varsayıldı.
            // İlk sözleşme bedeli sözleşme kalemlerinden doldurulur.
            migrationBuilder.Sql(@"UPDATE ""Hakedisler"" h SET ""IlkSozlesmeBedeli"" = COALESCE((
                SELECT SUM(ROUND(k.""Miktar"" * k.""BirimFiyat"", 2)) FROM ""SozlesmeKalemleri"" k WHERE k.""SozlesmeId"" = h.""SozlesmeId""), 0);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AliciTuru",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "AvansMahsupKatsayisi",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "AvansTutari",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "DamgaVergisiOrani",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "GecikmeCezasiTavanOrani",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "GunlukGecikmeCezasiOrani",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "HesapModu",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "StopajOrani",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "TevkifatEsigiKdvDahil",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "TevkifatKodu",
                table: "Sozlesmeler");

            migrationBuilder.DropColumn(
                name: "AliciTuru",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "AvansMahsupKatsayisi",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "AvansTutari",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "DamgaVergisiOrani",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "GecikmeCezasiTavanOrani",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "GecikmeGunu",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "GunlukGecikmeCezasiOrani",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "HesapModu",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "IlkSozlesmeBedeli",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "OncekiGecikmeGunu",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "StopajOrani",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "TevkifatEsigiKdvDahil",
                table: "Hakedisler");

            migrationBuilder.DropColumn(
                name: "TevkifatKodu",
                table: "Hakedisler");
        }
    }
}
