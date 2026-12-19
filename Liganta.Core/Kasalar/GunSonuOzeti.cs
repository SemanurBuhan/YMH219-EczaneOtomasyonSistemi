using Liganta.Core.Urunler;

namespace Liganta.Core.Kasalar;

public sealed class GunSonuOzeti
{
    public Guid KasaOturumuId { get; }

    public DateTime AcilisZamani { get; }

    public DateTime? KapanisZamani { get; }

    public bool OtomatikAcildi { get; }

    public decimal AcilisNakdi { get; }

    public decimal NakitSatisToplami { get; }

    public decimal NakitTahsilatToplami { get; }

    public decimal ParaYatirmaToplami { get; }

    public decimal MasrafToplami { get; }

    public decimal ParaCekmeToplami { get; }

    public decimal BeklenenNakit { get; }

    public decimal? SayilanNakit { get; }

    public decimal? SayimFarki { get; }

    public KasaFarkTuru FarkTuru { get; }

    public decimal KartToplami { get; }

    public decimal? PosToplami { get; }

    public decimal? PosFarki { get; }

    public int HareketSayisi { get; }

    public bool KapandiMi => KapanisZamani is not null;

    private GunSonuOzeti(KasaOturumu oturum)
    {
        KasaOturumuId = oturum.Id;
        AcilisZamani = oturum.AcilisZamani;
        KapanisZamani = oturum.KapanisZamani;
        OtomatikAcildi = oturum.OtomatikAcildi;
        AcilisNakdi = oturum.AcilisNakdi;
        NakitSatisToplami = oturum.NakitSatisToplami;
        NakitTahsilatToplami = oturum.Hareketler.Where(h => h.Tur == KasaHareketTuru.NakitTahsilat).Sum(h => h.Tutar);
        ParaYatirmaToplami = oturum.ParaYatirmaToplami;
        MasrafToplami = oturum.MasrafToplami;
        ParaCekmeToplami = oturum.ParaCekmeToplami;
        BeklenenNakit = oturum.BeklenenNakit;
        SayilanNakit = oturum.SayilanNakit;
        SayimFarki = oturum.SayimFarki;
        FarkTuru = oturum.FarkTuru;
        KartToplami = oturum.KartToplami;
        PosToplami = oturum.PosToplami;
        PosFarki = oturum.PosFarki;
        HareketSayisi = oturum.Hareketler.Count;
    }

    public static GunSonuOzeti Olustur(KasaOturumu oturum)
    {
        ArgumentNullException.ThrowIfNull(oturum);
        return new GunSonuOzeti(oturum);
    }

    public string FarkMetni => FarkTuru switch
    {
        KasaFarkTuru.Fazla => $"Kasa {Para.Metin(Math.Abs(SayimFarki!.Value))} fazla.",
        KasaFarkTuru.Eksik => $"Kasa {Para.Metin(Math.Abs(SayimFarki!.Value))} eksik.",
        _ => SayilanNakit is null ? "Henüz sayılmadı." : "Kasa tuttu, fark yok."
    };

    public string PosMetni => PosFarki switch
    {
        null => $"Kartlı toplam {Para.Metin(KartToplami)}; POS toplamı girilmedi.",
        0 => $"Kartlı toplam {Para.Metin(KartToplami)}, POS ile aynı.",
        > 0 => $"POS toplamı kayıttan {Para.Metin(PosFarki.Value)} fazla. Kasaya yazılmamış kartlı satış olabilir.",
        _ => $"POS toplamı kayıttan {Para.Metin(-PosFarki.Value)} az. İptal edilen ya da geçmeyen bir kart ödemesi olabilir."
    };
}
