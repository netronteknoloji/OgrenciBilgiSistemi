-- SinifYoklamaDersKayitlari migration'ının elle uygulanabilir karşılığı.
-- Tekrar çalıştırılabilir; her okul DB'sinde çalıştırın.
-- DİKKAT: API bu tabloya yoklama kaydıyla aynı transaction'da yazar; betik API güncellemesinden ÖNCE
-- çalıştırılmalı, yoksa mobilden yoklama kaydedilemez.
-- Her sınıfın her günündeki her dersin yoklamasını kimin aldığını tutar.
IF OBJECT_ID(N'[SinifYoklamaDersKayitlari]') IS NULL
BEGIN
    CREATE TABLE [SinifYoklamaDersKayitlari] (
        [SinifYoklamaDersKaydiId] int NOT NULL IDENTITY(1, 1),
        [BirimId] int NOT NULL,
        [Tarih] date NOT NULL,
        [DersNo] tinyint NOT NULL,
        [KullaniciId] int NOT NULL,
        [KayitTarihi] datetime2 NOT NULL,
        [GuncellenmeTarihi] datetime2 NULL,
        CONSTRAINT [PK_SinifYoklamaDersKayitlari] PRIMARY KEY ([SinifYoklamaDersKaydiId]),
        CONSTRAINT [CK_SinifYoklamaDersKaydi_DersNo] CHECK ([DersNo] BETWEEN 1 AND 8),
        CONSTRAINT [FK_SinifYoklamaDersKayitlari_Birimler_BirimId] FOREIGN KEY ([BirimId]) REFERENCES [Birimler] ([BirimId]),
        CONSTRAINT [FK_SinifYoklamaDersKayitlari_Kullanicilar_KullaniciId] FOREIGN KEY ([KullaniciId]) REFERENCES [Kullanicilar] ([KullaniciId])
    );

    CREATE UNIQUE INDEX [IX_SinifYoklamaDersKayitlari_BirimId_Tarih_DersNo]
        ON [SinifYoklamaDersKayitlari] ([BirimId], [Tarih], [DersNo]);
    CREATE INDEX [IX_SinifYoklamaDersKayitlari_KullaniciId]
        ON [SinifYoklamaDersKayitlari] ([KullaniciId]);
    CREATE INDEX [IX_SinifYoklamaDersKayitlari_Tarih]
        ON [SinifYoklamaDersKayitlari] ([Tarih]);
END;

-- Migration geçmişine kayıt: sonraki EF idempotent betiği bu adımı tekrar denemesin.
-- Yalnızca EF ile yönetilen DB'lerde (InitialCreate kaydı olan) yazılır; geçmişi boş DB'de sıra bozulmasın diye atlanır.
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NOT NULL
   AND EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20260701083716_InitialCreate')
   AND NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261205143406_SinifYoklamaDersKayitlari')
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES (N'20261205143406_SinifYoklamaDersKayitlari', N'10.0.9');
