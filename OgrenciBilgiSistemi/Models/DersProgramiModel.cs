using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OgrenciBilgiSistemi.Models
{
    // Haftalık ders programı: sınıfın hangi gün hangi dersine hangi öğretmen girer.
    // Yoklama takibinde "alınmayan dersin sorumlusu" buradan okunur (Shared/Kurallar/YoklamaTakipKurallari).
    // (BirimId, Gun, DersNo) tekildir; boş saat için satır tutulmaz.
    public class DersProgramiModel
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int DersProgramiId { get; set; }

        public int BirimId { get; set; }

        [ForeignKey(nameof(BirimId))]
        [ValidateNever]
        public virtual BirimModel Birim { get; set; } = null!;

        // ISO hafta günü: 1 = Pazartesi … 7 = Pazar
        public byte Gun { get; set; }

        // 1-8
        public byte DersNo { get; set; }

        public int KullaniciId { get; set; }

        [ForeignKey(nameof(KullaniciId))]
        [ValidateNever]
        public virtual KullaniciModel Kullanici { get; set; } = null!;
    }
}
