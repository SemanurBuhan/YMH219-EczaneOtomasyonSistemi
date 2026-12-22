using System.Text.Json;
using Liganta.Core.Metin;
using Liganta.Core.Urunler;

namespace Liganta.Core.Sut;

public class SutKurali
{
    public const int KodEnFazlaUzunluk = 40;
    public const int AciklamaEnFazlaUzunluk = 400;
    public const int KapsamDegeriEnFazlaUzunluk = 80;
    public const int KaynakEnFazlaUzunluk = 300;
    public const string OrnekKaynakOneki = "Örnek kural";

    private string _kod = string.Empty;
    private string _aciklama = string.Empty;
    private string _kapsamDegeri = string.Empty;
    private string _kosul = "{}";
    private string _kaynak = string.Empty;

    public Guid Id { get; private set; }

    public string Kod
    {
        get => _kod;
        private set => _kod = Gerekli(value, "Kural kodu", KodEnFazlaUzunluk).ToUpperInvariant();
    }

    public RiskliIlacGrubu? RiskliGrup { get; private set; }

    public string Aciklama
    {
        get => _aciklama;
        private set => _aciklama = Gerekli(value, "Kural açıklaması", AciklamaEnFazlaUzunluk);
    }

    public SutKuralTipi Tip { get; private set; }

    public SutKapsamTipi KapsamTipi { get; private set; }

    public string KapsamDegeri
    {
        get => _kapsamDegeri;
        private set => _kapsamDegeri = Gerekli(value, "Kapsam değeri", KapsamDegeriEnFazlaUzunluk);
    }

    public string Kosul
    {
        get => _kosul;
        private set => _kosul = KosulDogrula(value);
    }

    public SutKuralSonucu Sonuc { get; private set; }

    public DateOnly GecerlilikBaslangic { get; private set; }

    public DateOnly? GecerlilikBitis { get; private set; }

    public string Kaynak
    {
        get => _kaynak;
        private set => _kaynak = Gerekli(value, "Kaynak", KaynakEnFazlaUzunluk);
    }

    public DateTime? OnayZamani { get; private set; }

    public Guid? OnaylayanKullaniciId { get; private set; }

    public bool OnayliMi => OnayZamani is not null;

    protected SutKurali()
    {
    }

    public SutKurali(
        string kod,
        RiskliIlacGrubu? riskliGrup,
        string aciklama,
        SutKuralTipi tip,
        SutKapsamTipi kapsamTipi,
        string kapsamDegeri,
        string kosul,
        SutKuralSonucu sonuc,
        DateOnly gecerlilikBaslangic,
        string kaynak)
    {
        if (!Enum.IsDefined(tip) || !Enum.IsDefined(kapsamTipi) || !Enum.IsDefined(sonuc))
        {
            throw new SutHatasi("Kural tipi, kapsamı ve sonucu tanımlı değerlerden biri olmalı.");
        }
        Id = Guid.NewGuid();
        Kod = kod;
        RiskliGrup = riskliGrup;
        Aciklama = aciklama;
        Tip = tip;
        KapsamTipi = kapsamTipi;
        KapsamDegeri = kapsamDegeri;
        Kosul = kosul;
        Sonuc = sonuc;
        GecerlilikBaslangic = gecerlilikBaslangic;
        Kaynak = kaynak;
    }

    public bool OrnekMi => Kaynak.StartsWith(OrnekKaynakOneki, StringComparison.OrdinalIgnoreCase);

    public bool KapsamaGirerMi(string ilacAdi, string etkenMadde, string? atcKodu, ReceteTuru receteTuru) => KapsamTipi switch
    {
        SutKapsamTipi.Atc => atcKodu is not null && atcKodu.Trim().StartsWith(KapsamDegeri, StringComparison.OrdinalIgnoreCase),
        SutKapsamTipi.EtkenMadde => TurkceArama.Iceriyor(etkenMadde, KapsamDegeri),
        SutKapsamTipi.UrunGrubu => TurkceArama.Iceriyor(ilacAdi, KapsamDegeri.Replace('-', ' ')),
        SutKapsamTipi.ReceteTuru => string.Equals(receteTuru.ToString(), KapsamDegeri, StringComparison.OrdinalIgnoreCase),
        _ => false
    };

    public bool TarihteGecerliMi(DateOnly tarih) =>
        OnayliMi && tarih >= GecerlilikBaslangic && (GecerlilikBitis is not { } bitis || tarih <= bitis);

    public void Onayla(DateTime zaman, Guid onaylayanKullaniciId)
    {
        if (onaylayanKullaniciId == Guid.Empty)
        {
            throw new SutHatasi("Kuralı onaylayan kullanıcı belli olmalı.");
        }
        OnayZamani ??= zaman;
        OnaylayanKullaniciId ??= onaylayanKullaniciId;
    }

    public void OnayiSistemdenVer(DateTime zaman)
    {
        OnayZamani ??= zaman;
    }

    public void Sonlandir(DateOnly bitis)
    {
        if (bitis < GecerlilikBaslangic)
        {
            throw new SutHatasi("Bitiş tarihi başlangıçtan önce olamaz. Kural silinmez, yalnızca sonlandırılır.");
        }
        if (GecerlilikBitis is { } mevcut && mevcut < bitis)
        {
            throw new SutHatasi("Kural zaten daha erken bir tarihte sonlanmış.");
        }
        GecerlilikBitis = bitis;
    }

    private static string Gerekli(string? deger, string alan, int enFazla)
    {
        var temiz = string.Join(' ', (deger ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (temiz.Length == 0)
        {
            throw new SutHatasi($"{alan} boş olamaz.");
        }
        if (temiz.Length > enFazla)
        {
            throw new SutHatasi($"{alan} en fazla {enFazla} karakter olabilir.");
        }
        return temiz;
    }

    private static string KosulDogrula(string? kosul)
    {
        if (string.IsNullOrWhiteSpace(kosul))
        {
            throw new SutHatasi("Kural koşulu boş olamaz; koşul yoksa {} yazın.");
        }
        try
        {
            using var belge = JsonDocument.Parse(kosul);
            if (belge.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new SutHatasi("Kural koşulu bir JSON nesnesi olmalı.");
            }
            return kosul.Trim();
        }
        catch (JsonException)
        {
            throw new SutHatasi("Kural koşulu geçerli bir JSON olmalı.");
        }
    }

    public override string ToString() => $"{Kod}: {Aciklama}";
}
