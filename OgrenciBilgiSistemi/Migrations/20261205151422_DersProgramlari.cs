using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OgrenciBilgiSistemi.Migrations
{
    /// <inheritdoc />
    public partial class DersProgramlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DersProgramlari",
                columns: table => new
                {
                    DersProgramiId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BirimId = table.Column<int>(type: "int", nullable: false),
                    Gun = table.Column<byte>(type: "tinyint", nullable: false),
                    DersNo = table.Column<byte>(type: "tinyint", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DersProgramlari", x => x.DersProgramiId);
                    table.CheckConstraint("CK_DersProgrami_DersNo", "[DersNo] BETWEEN 1 AND 8");
                    table.CheckConstraint("CK_DersProgrami_Gun", "[Gun] BETWEEN 1 AND 7");
                    table.ForeignKey(
                        name: "FK_DersProgramlari_Birimler_BirimId",
                        column: x => x.BirimId,
                        principalTable: "Birimler",
                        principalColumn: "BirimId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DersProgramlari_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "KullaniciId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "MenuOgeler",
                columns: new[] { "Id", "Action", "AnaMenuId", "Baslik", "Controller", "GerekliRole", "Sirala" },
                values: new object[] { 36, "Index", 2, "Ders Programı", "DersProgrami", null, 3 });

            migrationBuilder.CreateIndex(
                name: "IX_DersProgramlari_BirimId_Gun_DersNo",
                table: "DersProgramlari",
                columns: new[] { "BirimId", "Gun", "DersNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DersProgramlari_KullaniciId",
                table: "DersProgramlari",
                column: "KullaniciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DersProgramlari");

            migrationBuilder.DeleteData(
                table: "MenuOgeler",
                keyColumn: "Id",
                keyValue: 36);
        }
    }
}
