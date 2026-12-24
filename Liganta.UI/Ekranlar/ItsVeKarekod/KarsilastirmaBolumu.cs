using DevExpress.XtraEditors;
using Liganta.Core.Arayuzler;
using Liganta.Core.Isler;
using Liganta.Core.Its;
using Liganta.UI.Ekranlar.SutTakibi;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.ItsVeKarekod;

public sealed record FarkSatiri(ItsFarki Fark)
{
    public string Urun => Fark.UrunAdi;

    public string SeriNo => Fark.SeriNo;

    public string Program => Fark.ProgramDurumu;

    public string Its => Fark.ItsDurumu;

    public string Aciklama => Fark.Aciklama;

    public string Islem => Fark.IslemAdi;
}

public sealed class KarsilastirmaBolumu : TabloBolumu<FarkSatiri>
{
    private readonly IItsKarsilastirmaServisi _servis;
    private readonly SimpleButton _karsilastir;
    private List<ItsFarki> _farklar = [];
    private int _kutuSayisi;
    private DateTime _zaman;

    public KarsilastirmaBolumu(TemaYoneticisi tema, IItsKarsilastirmaServisi servis, SemaphoreSlim kilit, IsTakipcisi isler)
        : this(tema, servis, kilit, isler, new SimpleButton { Text = "Şimdi karşılaştır" })
    {
    }

    private KarsilastirmaBolumu(TemaYoneticisi tema, IItsKarsilastirmaServisi servis, SemaphoreSlim kilit, IsTakipcisi isler, SimpleButton karsilastir)
        : base(tema, kilit, isler, "İTS stok karşılaştırma", nameof(FarkSatiri.Islem),
        [
            new(nameof(FarkSatiri.Urun), "Ürün", 230, 120),
            new(nameof(FarkSatiri.SeriNo), "Seri no", 130, 110),
            new(nameof(FarkSatiri.Program), "Programda", 100, 90),
            new(nameof(FarkSatiri.Its), "İTS'de", 100, 80),
            new(nameof(FarkSatiri.Aciklama), "Olası neden", 330, 160),
            new(nameof(FarkSatiri.Islem), "İşlem", 110, 100)
        ], karsilastir)
    {
        ArgumentNullException.ThrowIfNull(servis);
        _servis = servis;
        _karsilastir = karsilastir;
        _karsilastir.Click += (_, _) => Calistir(YukleAsync, "its-karsilastir");
        Aciklama = "Stoktaki karekodlu kutular İTS kayıtlarıyla karşılaştırılıyor.";
    }

    protected override async Task YukleAsync()
    {
        MesajGoster(string.Empty, DurumRengi.Bilgi);
        var sonuc = await KilitliAsync(() => _servis.KarsilastirAsync(Iptal));
        if (IsDisposed)
        {
            return;
        }
        _farklar = [.. sonuc.Farklar];
        _kutuSayisi = sonuc.KutuSayisi;
        _zaman = sonuc.Zaman;
        Goster();
    }

    protected override void IslemTiklandi(FarkSatiri satir)
    {
        var fark = satir.Fark;
        if (fark.StokDegisirMi && !OnayPenceresi.Sor(FindForm(), OnayMetni(fark), fark.IslemAdi))
        {
            return;
        }
        Calistir(async () =>
        {
            var sonuc = await KilitliAsync(() => _servis.FarkiGiderAsync(fark, Iptal));
            if (IsDisposed)
            {
                return;
            }
            if (sonuc.Tamamlandi)
            {
                _farklar.Remove(fark);
                Goster();
            }
            MesajGoster(sonuc.Mesaj, sonuc.Tamamlandi ? DurumRengi.Uygun : DurumRengi.Uyari);
        }, "its-fark");
    }

    private void Goster()
    {
        Aciklama = _farklar.Count == 0
            ? $"{_kutuSayisi.ToString("N0", Turkce)} karekodlu kutu karşılaştırıldı, hepsi tutuyor. Son karşılaştırma: {ZamanMetni(_zaman)}. Program açıkken her gece kendiliğinden yapılır."
            : $"{_kutuSayisi.ToString("N0", Turkce)} karekodlu kutu karşılaştırıldı, {_farklar.Count} kutu tutmuyor. Son karşılaştırma: {ZamanMetni(_zaman)}. Program açıkken her gece kendiliğinden yapılır.";
        SatirlariGoster(_farklar.Select(f => new FarkSatiri(f)).ToList(), "Stok ile İTS arasında fark yok.");
        Parent?.PerformLayout();
    }

    private static string OnayMetni(ItsFarki fark) => fark.Tur switch
    {
        ItsFarkTuru.StokKaydiYok => $"{fark.UrunAdi}\nSeri no {fark.SeriNo}, miadı {SktMetni(fark.SonKullanmaTarihi)}\n\nKutu elinizdeyse stoğa alınır.",
        ItsFarkTuru.DeaktifKutuStokta => $"{fark.UrunAdi}\nSeri no {fark.SeriNo}\n\nKutu İTS'de kapatılmış. Stoktan düşülür, raftan ayırmanız gerekir.",
        _ => $"{fark.UrunAdi}\nSeri no {fark.SeriNo}\n\nKutu rafta yoksa stoktan düşülür. Kasaya para yazılmaz; ödemesi alındıysa Kasa ekranından işleyin."
    };
}
