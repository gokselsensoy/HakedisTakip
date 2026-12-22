using System;
using BuildingBlocks.Application.Tenancy;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modules.ProgressPayment.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Faz2Modul : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sozlesmeler_Projeler_ProjeId",
                table: "Sozlesmeler");

            // "Projeler" bilerek silinmez: EF'in ürettiği DropTable kaldırıldı. Tabloyu Projects modülünün
            // InitialCreate migration'ı kendi şemasına kopyalar ve ancak ondan sonra siler.

            migrationBuilder.DropIndex(
                name: "IX_Taseronlar_VergiNo",
                table: "Taseronlar");

            migrationBuilder.EnsureSchema(
                name: "progress_payment");

            migrationBuilder.RenameTable(
                name: "Taseronlar",
                newName: "Taseronlar",
                newSchema: "progress_payment");

            migrationBuilder.RenameTable(
                name: "Sozlesmeler",
                newName: "Sozlesmeler",
                newSchema: "progress_payment");

            migrationBuilder.RenameTable(
                name: "SozlesmeKalemleri",
                newName: "SozlesmeKalemleri",
                newSchema: "progress_payment");

            migrationBuilder.RenameTable(
                name: "Hakedisler",
                newName: "Hakedisler",
                newSchema: "progress_payment");

            migrationBuilder.RenameTable(
                name: "HakedisKesintileri",
                newName: "HakedisKesintileri",
                newSchema: "progress_payment");

            migrationBuilder.RenameTable(
                name: "HakedisKalemleri",
                newName: "HakedisKalemleri",
                newSchema: "progress_payment");

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "progress_payment",
                table: "Taseronlar",
                type: "uuid",
                nullable: false,
                defaultValue: WellKnownTenants.Demo);

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "progress_payment",
                table: "Sozlesmeler",
                type: "uuid",
                nullable: false,
                defaultValue: WellKnownTenants.Demo);

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "progress_payment",
                table: "Hakedisler",
                type: "uuid",
                nullable: false,
                defaultValue: WellKnownTenants.Demo);

            // Varsayılan yalnız mevcut satırları demo firmasına bağlamak içindi. Kolonda kalırsa firması unutulan bir
            // kayıt sessizce demo firmasına düşer; kaldırılınca hata verir.
            foreach (var table in new[] { "Taseronlar", "Sozlesmeler", "Hakedisler" })
                migrationBuilder.Sql($"""ALTER TABLE progress_payment."{table}" ALTER COLUMN "TenantId" DROP DEFAULT;""");

            migrationBuilder.CreateTable(
                name: "OutboxMessages",
                schema: "progress_payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Payload = table.Column<string>(type: "jsonb", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NextAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    LastError = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Taseronlar_TenantId",
                schema: "progress_payment",
                table: "Taseronlar",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Taseronlar_TenantId_VergiNo",
                schema: "progress_payment",
                table: "Taseronlar",
                columns: new[] { "TenantId", "VergiNo" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Sozlesmeler_TenantId",
                schema: "progress_payment",
                table: "Sozlesmeler",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Hakedisler_TenantId",
                schema: "progress_payment",
                table: "Hakedisler",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_OccurredAt",
                schema: "progress_payment",
                table: "OutboxMessages",
                column: "OccurredAt",
                filter: "\"ProcessedAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            throw new NotSupportedException(
                "Bu migration geri alınamaz: proje kayıtları Projects modülünün şemasına taşındı. Yedekten dönün.");
    }
}
