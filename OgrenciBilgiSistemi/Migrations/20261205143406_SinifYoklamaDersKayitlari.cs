using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OgrenciBilgiSistemi.Migrations
{
    /// <inheritdoc />
    public partial class SinifYoklamaDersKayitlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SinifYoklamaDersKayitlari",
                columns: table => new
                {
                    SinifYoklamaDersKaydiId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BirimId = table.Column<int>(type: "int", nullable: false),
                    Tarih = table.Column<DateTime>(type: "date", nullable: false),
                    DersNo = table.Column<byte>(type: "tinyint", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false),
                    KayitTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellenmeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SinifYoklamaDersKayitlari", x => x.SinifYoklamaDersKaydiId);
                    table.CheckConstraint("CK_SinifYoklamaDersKaydi_DersNo", "[DersNo] BETWEEN 1 AND 8");
                    table.ForeignKey(
                        name: "FK_SinifYoklamaDersKayitlari_Birimler_BirimId",
                        column: x => x.BirimId,
                        principalTable: "Birimler",
                        principalColumn: "BirimId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SinifYoklamaDersKayitlari_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "KullaniciId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SinifYoklamaDersKayitlari_BirimId_Tarih_DersNo",
                table: "SinifYoklamaDersKayitlari",
                columns: new[] { "BirimId", "Tarih", "DersNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SinifYoklamaDersKayitlari_KullaniciId",
                table: "SinifYoklamaDersKayitlari",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_SinifYoklamaDersKayitlari_Tarih",
                table: "SinifYoklamaDersKayitlari",
                column: "Tarih");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SinifYoklamaDersKayitlari");
        }
    }
}
