using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OgrenciBilgiSistemi.Models
{
    // Bir sınıfın bir günündeki bir dersin yoklamasını kimin aldığı.
    // SinifYoklamalar öğrenci başına günlük tek satır tutar ve öğretmeni yalnızca ilk kayıtta yazar;
    // ders bazında öğretmen bu tablodan okunur. (BirimId, Tarih, DersNo) tekildir, tekrar kayıtta
    // son kaydeden yazılır. Yazan yalnızca API (TopluYoklamaKaydetAsync, aynı transaction).
    public class SinifYoklamaDersKaydiModel
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int SinifYoklamaDersKaydiId { get; set; }

        public int BirimId { get; set; }

        [ForeignKey(nameof(BirimId))]
        [ValidateNever]
        public virtual BirimModel Birim { get; set; } = null!;

        [Column(TypeName = "date")]
        public DateTime Tarih { get; set; }

        // 1-8
        public byte DersNo { get; set; }

        public int KullaniciId { get; set; }

        [ForeignKey(nameof(KullaniciId))]
        [ValidateNever]
        public virtual KullaniciModel Kullanici { get; set; } = null!;

        public DateTime KayitTarihi { get; set; }
        public DateTime? GuncellenmeTarihi { get; set; }
    }
}
