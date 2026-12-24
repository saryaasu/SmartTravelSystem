-- Akıllı Seyahat veritabanı (SQLite), şema sürümü 1.
-- Geziler ana tablodur; gezi silinince ona bağlı bütün kayıtlar da silinir.

CREATE TABLE Destinasyonlar (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    Ad          TEXT NOT NULL,
    Bolge       TEXT NOT NULL DEFAULT '',
    Ulke        TEXT NOT NULL DEFAULT '',
    UlkeKodu    TEXT NOT NULL DEFAULT '',
    Enlem       REAL NOT NULL,
    Boylam      REAL NOT NULL,
    SaatDilimi  TEXT NOT NULL DEFAULT '',
    Nufus       INTEGER NOT NULL DEFAULT 0,
    UNIQUE (Ad, Enlem, Boylam)
);

CREATE TABLE Geziler (
    Id             TEXT PRIMARY KEY,
    VarisId        INTEGER NOT NULL REFERENCES Destinasyonlar (Id),
    CikisId        INTEGER REFERENCES Destinasyonlar (Id),
    Baslangic      TEXT NOT NULL,
    GunSayisi      INTEGER NOT NULL CHECK (GunSayisi > 0),
    Yetiskin       INTEGER NOT NULL,
    Cocuk          INTEGER NOT NULL,
    Tempo          TEXT NOT NULL,
    ButceDuzeyi    TEXT NOT NULL,
    Ulasim         TEXT NOT NULL,
    IlgiAlanlari   INTEGER NOT NULL DEFAULT 0,
    ToplamButce    NUMERIC NOT NULL DEFAULT 0,
    YaricapKm      INTEGER NOT NULL,
    Hakkinda       TEXT NOT NULL DEFAULT '',
    HakkindaUrl    TEXT NOT NULL DEFAULT '',
    FotografUrl    TEXT NOT NULL DEFAULT '',
    Kur            NUMERIC,
    KurTarihi      TEXT NOT NULL DEFAULT '',
    Notlar         TEXT NOT NULL DEFAULT ''
);

CREATE TABLE Yerler (
    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
    GeziId       TEXT NOT NULL REFERENCES Geziler (Id) ON DELETE CASCADE,
    KaynakId     TEXT NOT NULL,
    Ad           TEXT NOT NULL,
    Tur          TEXT NOT NULL,
    Kategori     TEXT NOT NULL,
    Enlem        REAL NOT NULL,
    Boylam       REAL NOT NULL,
    OneriPuani   REAL NOT NULL,
    Aciklama     TEXT NOT NULL,
    Adres        TEXT NOT NULL,
    FotografUrl  TEXT NOT NULL,
    KapaliAlan   INTEGER NOT NULL,
    ZiyaretDk    INTEGER NOT NULL,
    UzaklikKm    REAL NOT NULL,
    IlgiAlani    INTEGER NOT NULL
);

-- Kullanıcının "mutlaka plana girsin" ya da "plandan çıkar" dediği yerler.
CREATE TABLE YerTercihleri (
    GeziId    TEXT NOT NULL REFERENCES Geziler (Id) ON DELETE CASCADE,
    KaynakId  TEXT NOT NULL,
    Tercih    TEXT NOT NULL CHECK (Tercih IN ('Sabit', 'Haric')),
    PRIMARY KEY (GeziId, KaynakId, Tercih)
);

CREATE TABLE PlanDuraklari (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    GeziId    TEXT NOT NULL REFERENCES Geziler (Id) ON DELETE CASCADE,
    YerId     INTEGER REFERENCES Yerler (Id) ON DELETE SET NULL,
    Gun       INTEGER NOT NULL,
    Tarih     TEXT NOT NULL,
    Baslama   TEXT NOT NULL,
    Bitis     TEXT NOT NULL,
    Tur       TEXT NOT NULL,
    Baslik    TEXT NOT NULL,
    Aciklama  TEXT NOT NULL,
    Enlem     REAL NOT NULL,
    Boylam    REAL NOT NULL
);

CREATE TABLE HavaDurumu (
    Id             INTEGER PRIMARY KEY AUTOINCREMENT,
    GeziId         TEXT NOT NULL REFERENCES Geziler (Id) ON DELETE CASCADE,
    Tarih          TEXT NOT NULL,
    EnDusuk        REAL NOT NULL,
    EnYuksek       REAL NOT NULL,
    YagmurMm       REAL NOT NULL,
    KarCm          REAL NOT NULL,
    YagisOlasiligi INTEGER NOT NULL,
    RuzgarKmh      REAL NOT NULL,
    Uv             REAL,
    Ozet           TEXT NOT NULL,
    TahminMi       INTEGER NOT NULL
);

CREATE TABLE ValizEsyalari (
    Id      INTEGER PRIMARY KEY AUTOINCREMENT,
    GeziId  TEXT NOT NULL REFERENCES Geziler (Id) ON DELETE CASCADE,
    Grup    TEXT NOT NULL,
    Ad      TEXT NOT NULL,
    Miktar  TEXT NOT NULL,
    Neden   TEXT NOT NULL,
    Kondu   INTEGER NOT NULL
);

CREATE TABLE Yapilacaklar (
    Id         INTEGER PRIMARY KEY AUTOINCREMENT,
    GeziId     TEXT NOT NULL REFERENCES Geziler (Id) ON DELETE CASCADE,
    SonTarih   TEXT NOT NULL,
    Gorev      TEXT NOT NULL,
    Ayrinti    TEXT NOT NULL,
    Bitti      INTEGER NOT NULL
);

CREATE TABLE ButceKalemleri (
    Id         INTEGER PRIMARY KEY AUTOINCREMENT,
    GeziId     TEXT NOT NULL REFERENCES Geziler (Id) ON DELETE CASCADE,
    Kategori   TEXT NOT NULL,
    Planlanan  NUMERIC NOT NULL,
    Harcanan   NUMERIC NOT NULL,
    Ipucu      TEXT NOT NULL
);

CREATE TABLE Oneriler (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    GeziId    TEXT NOT NULL REFERENCES Geziler (Id) ON DELETE CASCADE,
    Tur       TEXT NOT NULL CHECK (Tur IN ('Lezzet', 'Semt')),
    Ad        TEXT NOT NULL,
    Aciklama  TEXT NOT NULL
);

CREATE TABLE Uyarilar (
    Id      INTEGER PRIMARY KEY AUTOINCREMENT,
    GeziId  TEXT NOT NULL REFERENCES Geziler (Id) ON DELETE CASCADE,
    Metin   TEXT NOT NULL
);

CREATE INDEX IX_Geziler_Baslangic ON Geziler (Baslangic);
CREATE INDEX IX_Yerler_GeziId ON Yerler (GeziId);
CREATE INDEX IX_PlanDuraklari_GeziId ON PlanDuraklari (GeziId);
CREATE INDEX IX_PlanDuraklari_YerId ON PlanDuraklari (YerId);
CREATE INDEX IX_HavaDurumu_GeziId ON HavaDurumu (GeziId);
CREATE INDEX IX_ValizEsyalari_GeziId ON ValizEsyalari (GeziId);
CREATE INDEX IX_Yapilacaklar_GeziId ON Yapilacaklar (GeziId);
CREATE INDEX IX_ButceKalemleri_GeziId ON ButceKalemleri (GeziId);
CREATE INDEX IX_Oneriler_GeziId ON Oneriler (GeziId);
CREATE INDEX IX_Uyarilar_GeziId ON Uyarilar (GeziId);

PRAGMA user_version = 1;
