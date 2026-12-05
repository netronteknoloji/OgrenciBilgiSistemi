namespace OgrenciBilgiSistemi.Shared.Kurallar
{
    /// <summary>
    /// Sınıf yoklaması takibi: haftalık ders programına göre hangi dersin yoklaması alınmadı.
    /// Ders saati yok; programda olup o gün yoklaması alınmamış her ders "alınmadı" sayılır
    /// (günün henüz işlenmemiş dersleri dahil). Geçmiş günler de güncel programa göre değerlendirilir.
    /// </summary>
    public static class YoklamaTakipKurallari
    {
        /// <summary>DersProgramlari.Gun değeri: ISO hafta günü, 1 = Pazartesi … 7 = Pazar.</summary>
        public static int IsoGun(DateTime tarih) => ((int)tarih.DayOfWeek + 6) % 7 + 1;

        /// <summary>
        /// Programdaki (sınıf, ders, öğretmen) satırlarından o gün yoklaması alınmamış olanlar.
        /// <paramref name="alinanlar"/>: sınıf Id → yoklaması alınan ders numaraları.
        /// </summary>
        public static List<(int BirimId, int DersNo, int KullaniciId)> AlinmayanDersler(
            IEnumerable<(int BirimId, int DersNo, int KullaniciId)> program,
            IReadOnlyDictionary<int, HashSet<int>> alinanlar)
            => program
                .Where(p => !(alinanlar.TryGetValue(p.BirimId, out var dersler) && dersler.Contains(p.DersNo)))
                .ToList();
    }
}
