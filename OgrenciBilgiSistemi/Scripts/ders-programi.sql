-- DersProgramlari migration'ının elle uygulanabilir karşılığı.
-- Tekrar çalıştırılabilir; her okul DB'sinde çalıştırın.
-- Haftalık ders programı (yoklama almayan öğretmen takibi) + Öğretmenler > Ders Programı menüsü (Id 36).
-- Admin dışındaki kullanıcılara menü yetkisi Kullanıcı İşlemleri ekranından verilir.
-- DİKKAT: dosya UTF-8; sqlcmd ile `-f 65001` vererek çalıştırın (yoksa menü adındaki "ı" bozuk yazılır).
IF OBJECT_ID(N'[DersProgramlari]') IS NULL
BEGIN
    CREATE TABLE [DersProgramlari] (
        [DersProgramiId] int NOT NULL IDENTITY(1, 1),
        [BirimId] int NOT NULL,
        [Gun] tinyint NOT NULL,
        [DersNo] tinyint NOT NULL,
        [KullaniciId] int NOT NULL,
        CONSTRAINT [PK_DersProgramlari] PRIMARY KEY ([DersProgramiId]),
        CONSTRAINT [CK_DersProgrami_DersNo] CHECK ([DersNo] BETWEEN 1 AND 8),
        CONSTRAINT [CK_DersProgrami_Gun] CHECK ([Gun] BETWEEN 1 AND 7),
        CONSTRAINT [FK_DersProgramlari_Birimler_BirimId] FOREIGN KEY ([BirimId]) REFERENCES [Birimler] ([BirimId]),
        CONSTRAINT [FK_DersProgramlari_Kullanicilar_KullaniciId] FOREIGN KEY ([KullaniciId]) REFERENCES [Kullanicilar] ([KullaniciId])
    );

    CREATE UNIQUE INDEX [IX_DersProgramlari_BirimId_Gun_DersNo]
        ON [DersProgramlari] ([BirimId], [Gun], [DersNo]);
    CREATE INDEX [IX_DersProgramlari_KullaniciId]
        ON [DersProgramlari] ([KullaniciId]);
END;

IF NOT EXISTS (SELECT 1 FROM MenuOgeler WHERE Id = 36)
BEGIN
    IF OBJECTPROPERTY(OBJECT_ID('MenuOgeler'), 'TableHasIdentity') = 1
        SET IDENTITY_INSERT MenuOgeler ON;

    INSERT INTO MenuOgeler (Id, [Action], AnaMenuId, Baslik, [Controller], GerekliRole, Sirala)
    VALUES (36, N'Index', 2, N'Ders Programı', N'DersProgrami', NULL, 3);

    IF OBJECTPROPERTY(OBJECT_ID('MenuOgeler'), 'TableHasIdentity') = 1
        SET IDENTITY_INSERT MenuOgeler OFF;
END;

-- Migration geçmişine kayıt: sonraki EF idempotent betiği bu adımı tekrar denemesin.
-- Yalnızca EF ile yönetilen DB'lerde (InitialCreate kaydı olan) yazılır; geçmişi boş DB'de sıra bozulmasın diye atlanır.
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NOT NULL
   AND EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20260701083716_InitialCreate')
   AND NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261205151422_DersProgramlari')
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES (N'20261205151422_DersProgramlari', N'10.0.9');
