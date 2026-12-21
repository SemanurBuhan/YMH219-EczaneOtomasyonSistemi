using System.Text.RegularExpressions;
using Liganta.Core.Urunler;

namespace Liganta.Core.Receteler;

public partial class Recete
{
    public const int EReceteNoEnAzUzunluk = 5;
    public const int EReceteNoEnFazlaUzunluk = 20;
    public const int DoktorAdiEnFazlaUzunluk = 100;
    public const int DoktorBransiEnFazlaUzunluk = 100;
    public const int KurumEnFazlaUzunluk = 30;
    public const int ProvizyonNoEnFazlaUzunluk = 30;
    public const int RetNedeniEnFazlaUzunluk = 300;
    public const string VarsayilanKurum = "SGK";

    private readonly List<ReceteKalemi> _kalemler = [];

    public Guid Id { get; private set; }

    public string EReceteNo { get; private set; }

    public Guid HastaId { get; private set; }

    public string DoktorAdi { get; private set; }

    public string? DoktorBransi { get; private set; }

    public DateOnly Tarih { get; private set; }

    public ReceteTuru ReceteTuru { get; private set; }

    public string Kurum { get; private set; }

    public KatilimStatusu KatilimStatusu { get; private set; }

    public bool ElleGirildi { get; private set; }

    public ReceteDurumu Durum { get; private set; }

    public string? ProvizyonNo { get; private set; }

    public string? RetNedeni { get; private set; }

    public Guid? SatisId { get; private set; }

    public decimal ReceteKatilimPayi { get; private set; }

    public DateTime KayitZamani { get; private set; }

    public Guid KaydedenKullaniciId { get; private set; }

    public DateTime SonIslemZamani { get; private set; }

    public IReadOnlyList<ReceteKalemi> Kalemler => _kalemler.AsReadOnly();

    public bool TumKalemlerEslendiMi => _kalemler.Count > 0 && _kalemler.All(k => k.TamamlandiMi);

    public decimal IlacToplami => _kalemler.Sum(k => k.IlacTutari);

    public decimal ToplamKatilimPayi => ReceteKatilimPayi + _kalemler.Sum(k => k.KatilimPayi);

    public decimal KurumPayi => Math.Max(0, IlacToplami - ToplamKatilimPayi);

    public bool OdenebilirMi => SatisId is null && Durum is ReceteDurumu.GidenKutusunda or ReceteDurumu.Karsilandi;

    public bool DegistirilebilirMi => Durum == ReceteDurumu.Taslak;

    protected Recete()
    {
        EReceteNo = null!;
        DoktorAdi = null!;
        Kurum = null!;
    }

    public Recete(string eReceteNo, Guid hastaId, string doktorAdi, string? doktorBransi, DateOnly tarih, ReceteTuru receteTuru, KatilimStatusu katilimStatusu, DateTime kayitZamani, Guid kaydedenKullaniciId, bool elleGirildi = false, string kurum = VarsayilanKurum)
    {
        if (hastaId == Guid.Empty)
        {
            throw new ReceteHatasi("Reçetenin hastası seçilmeli.");
        }
        if (kaydedenKullaniciId == Guid.Empty)
        {
            throw new ReceteHatasi("Reçeteyi giren kullanıcı belli olmalı.");
        }
        if (!Enum.IsDefined(receteTuru) || !Enum.IsDefined(katilimStatusu))
        {
            throw new ReceteHatasi("Reçete türü ve hastanın katılım durumu tanımlı değerlerden biri olmalı.");
        }
        Id = Guid.NewGuid();
        EReceteNo = EReceteNoDogrula(eReceteNo);
        HastaId = hastaId;
        DoktorAdi = Rapor.Zorunlu(doktorAdi, DoktorAdiEnFazlaUzunluk, "Doktor adı");
        DoktorBransi = Rapor.Secimli(doktorBransi, DoktorBransiEnFazlaUzunluk, "Doktor branşı");
        Tarih = tarih;
        ReceteTuru = receteTuru;
        KatilimStatusu = katilimStatusu;
        Kurum = Rapor.Zorunlu(kurum, KurumEnFazlaUzunluk, "Kurum").ToUpperInvariant();
        ElleGirildi = elleGirildi;
        Durum = ReceteDurumu.Taslak;
        KayitZamani = kayitZamani;
        KaydedenKullaniciId = kaydedenKullaniciId;
        SonIslemZamani = kayitZamani;
    }

    public static string EReceteNoDogrula(string? eReceteNo)
    {
        var temiz = (eReceteNo ?? string.Empty).Trim().ToUpperInvariant();
        if (temiz.Length < EReceteNoEnAzUzunluk || temiz.Length > EReceteNoEnFazlaUzunluk || !EReceteNoBicimi().IsMatch(temiz))
        {
            throw new ReceteHatasi($"E-reçete numarası {EReceteNoEnAzUzunluk}-{EReceteNoEnFazlaUzunluk} karakter, yalnızca harf ve rakam olmalı. Reçetedeki numarayı kontrol edin.");
        }
        return temiz;
    }

    public ReceteKalemi KalemEkle(string ilacAdi, string etkenMadde, string? atcKodu, string doz, int kutuAdedi, int kullanimSuresiGun, Guid? raporId = null)
    {
        DegistirilebilirOlmali();
        var kalem = new ReceteKalemi(Id, _kalemler.Count + 1, ilacAdi, etkenMadde, atcKodu, doz, kutuAdedi, kullanimSuresiGun, raporId);
        _kalemler.Add(kalem);
        KatilimPayiniSifirla();
        return kalem;
    }

    public EslenenKutu KutuEsle(Guid kalemId, Guid urunId, Guid karekodKutuId, string urunAdi, string hamKarekod, decimal birimFiyat, DateTime zaman)
    {
        DegistirilebilirOlmali();
        if (_kalemler.SelectMany(k => k.Kutular).Any(k => k.KarekodKutuId == karekodKutuId))
        {
            throw new ReceteHatasi("Bu kutu bu reçetede zaten okutuldu. Aynı karekod iki kez sayılmaz; başka bir kutu okutun.");
        }
        var kutu = KalemBul(kalemId).KutuEkle(urunId, karekodKutuId, urunAdi, hamKarekod, birimFiyat, zaman);
        KatilimPayiniSifirla();
        IslemYapildi(zaman);
        return kutu;
    }

    public void KutuEslemesiniKaldir(Guid eslenenKutuId, DateTime zaman)
    {
        DegistirilebilirOlmali();
        if (!_kalemler.Any(k => k.KutuCikar(eslenenKutuId)))
        {
            throw new ReceteHatasi("Bu kutu reçetede görünmüyor. Liste yenilenmiş olabilir.");
        }
        KatilimPayiniSifirla();
        IslemYapildi(zaman);
    }

    public void KatilimPayiAta(KatilimPayiHesabi hesap)
    {
        ArgumentNullException.ThrowIfNull(hesap);
        DegistirilebilirOlmali();
        if (hesap.ReceteId != Id)
        {
            throw new ReceteHatasi("Katılım payı hesabı başka bir reçeteye ait.");
        }
        foreach (var satir in hesap.Kalemler)
        {
            KalemBul(satir.KalemId).KatilimPayiAta(satir.KatilimPayi);
        }
        ReceteKatilimPayi = decimal.Round(hesap.ReceteBasiPay, 2, MidpointRounding.AwayFromZero);
    }

    public void GidenKutusunaAl(DateTime zaman)
    {
        DegistirilebilirOlmali();
        if (!TumKalemlerEslendiMi)
        {
            var eksik = _kalemler.First(k => !k.TamamlandiMi);
            throw new ReceteHatasi($"{eksik.IlacAdi} için {eksik.KutuAdedi - eksik.EslenenAdet} kutu daha okutulmalı. Bütün kutular okutulmadan reçete gönderilmez.");
        }
        Durum = ReceteDurumu.GidenKutusunda;
        IslemYapildi(zaman);
    }

    public void ProvizyonAl(string provizyonNo, DateTime zaman)
    {
        if (Durum == ReceteDurumu.Karsilandi && ProvizyonNo == provizyonNo?.Trim())
        {
            return;
        }
        if (Durum != ReceteDurumu.GidenKutusunda)
        {
            throw new ReceteHatasi("Yalnızca MEDULA'ya gönderilmeyi bekleyen reçete provizyon alabilir.");
        }
        ProvizyonNo = Rapor.Zorunlu(provizyonNo, ProvizyonNoEnFazlaUzunluk, "Provizyon numarası");
        RetNedeni = null;
        Durum = ReceteDurumu.Karsilandi;
        IslemYapildi(zaman);
    }

    public void Reddet(string neden, DateTime zaman)
    {
        if (Durum != ReceteDurumu.GidenKutusunda)
        {
            throw new ReceteHatasi("Yalnızca MEDULA'ya gönderilmeyi bekleyen reçete reddedilebilir.");
        }
        RetNedeni = Rapor.Zorunlu(neden, RetNedeniEnFazlaUzunluk, "Ret nedeni");
        Durum = ReceteDurumu.Reddedildi;
        IslemYapildi(zaman);
    }

    public void IptalEt(DateTime zaman)
    {
        if (Durum != ReceteDurumu.Taslak)
        {
            throw new ReceteHatasi("MEDULA'ya giden reçete buradan iptal edilemez; MEDULA'dan iptal ettirin.");
        }
        Durum = ReceteDurumu.IptalEdildi;
        IslemYapildi(zaman);
    }

    public void SatisaBagla(Guid satisId, DateTime zaman)
    {
        if (satisId == Guid.Empty)
        {
            throw new ReceteHatasi("Satış kimliği boş olamaz.");
        }
        if (!OdenebilirMi)
        {
            throw new ReceteHatasi(SatisId is null
                ? "Bu reçete henüz karşılanmadı ya da reddedildi; ödemesi alınamaz."
                : "Bu reçetenin ödemesi zaten alındı.");
        }
        SatisId = satisId;
        IslemYapildi(zaman);
    }

    public ReceteKalemi KalemBul(Guid kalemId) =>
        _kalemler.FirstOrDefault(k => k.Id == kalemId)
        ?? throw new ReceteHatasi("Bu ilaç satırı reçetede yok. Liste yenilenmiş olabilir.");

    public override string ToString() => $"{EReceteNo} ({Durum})";

    private void KatilimPayiniSifirla()
    {
        foreach (var kalem in _kalemler)
        {
            kalem.KatilimPayiAta(0);
        }
        ReceteKatilimPayi = 0;
    }

    private void DegistirilebilirOlmali()
    {
        if (!DegistirilebilirMi)
        {
            throw new ReceteHatasi("Bu reçete MEDULA'ya gönderildi; artık değiştirilemez.");
        }
    }

    private void IslemYapildi(DateTime zaman)
    {
        if (zaman > SonIslemZamani)
        {
            SonIslemZamani = zaman;
        }
    }

    [GeneratedRegex("^[A-Z0-9]+$")]
    private static partial Regex EReceteNoBicimi();
}
