using Liganta.Core.DisSistemler;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Satislar;

public class KutuAyirmaTestleri
{
    private const string GS = "\u001D";
    private const string Gtin14 = "08699504010015";
    private static readonly DateTime Baslangic = new(2026, 12, 19, 10, 0, 0);
    private static readonly TimeSpan Bekleme = TimeSpan.FromSeconds(5);

    private readonly ZamanlayiciliSahteSaat _saat = new(Baslangic);
    private readonly SimulatorAyarlari _ayarlar = new();
    private readonly SahteUrunRepository _urunler = new();
    private readonly SahteStokRepository _stok = new();
    private readonly SahteSatisRepository _satislar = new();
    private readonly SahteKarekodKutuRepository _kutular;
    private readonly SatisServisi _servis;
    private readonly IlacDisiUrun _urun;
    private readonly StokPartisi _parti;

    public KutuAyirmaTestleri()
    {
        _ayarlar.YanitGecikmesi = TimeSpan.Zero;
        _kutular = new SahteKarekodKutuRepository(_stok);
        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        var cozucu = new KarekodCozucu();
        var pos = new ZamanAsimliPosServisi(new PosSimulatoru(_ayarlar, _saat), _saat);
        _servis = new SatisServisi(_satislar, _urunler, _stok, _kutular, new StokServisi(_urunler, _stok, cozucu, _saat), cozucu, pos,
            new OturumYetkiDenetleyicisi(oturum), oturum, _saat, new SahteDenetimKaydedici());
        _urun = new IlacDisiUrun("Bepanthen Krem 30 g", new Barkod("8699504010015"), 150m, 20, 0, UrunKategorisi.Diger);
        _urunler.Urunler.Add(_urun);
        _parti = new StokPartisi(_urun.Id, "LOT1", new DateOnly(2027, 12, 31), 5, 90m, new DateTime(2026, 1, 1));
        _stok.Partiler.Add(_parti);
    }

    private static string Karekod(string seri) => $"01{Gtin14}1727123110LOT1{GS}21{seri}";

    private KarekodKutu KutuEkle(string seri)
    {
        var kutu = new KarekodKutu(_urun.Barkod, seri, "LOT1", new DateOnly(2027, 12, 31), _parti.Id);
        _stok.Kutular.Add(kutu);
        return kutu;
    }

    private async Task<Satis> KutuluSepetAsync(params string[] seriler)
    {
        var satis = await _servis.YeniSatisBaslatAsync();
        foreach (var seri in seriler)
        {
            await _servis.KarekodlaEkleAsync(satis.Id, Karekod(seri));
        }
        return satis;
    }

    [Fact]
    public async Task E08_Kart_Onaylaninca_Ayrilan_Kutu_Satildi_Olur_Ve_Stok_Duser()
    {
        var kutu = KutuEkle("SN1");
        var satis = await KutuluSepetAsync("SN1");

        var sonuc = await _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam).WaitAsync(Bekleme);

        Assert.True(sonuc.SatisTamamlandi);
        Assert.Equal(KarekodKutuDurumu.Satildi, kutu.Durum);
        Assert.Equal(4, _parti.Miktar);
        Assert.Single(_stok.Hareketler, h => h.Tur == StokHareketTuru.Satis);
    }

    [Fact]
    public async Task E08_Pos_Cevabi_Beklenirken_Kutu_Ayrilmis_Durur_Baska_Satisa_Eklenemez()
    {
        var kutu = KutuEkle("SN1");
        var satis = await KutuluSepetAsync("SN1");
        _ayarlar.YanitGecikmesi = TimeSpan.FromSeconds(2);

        var gorev = _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam);

        Assert.False(gorev.IsCompleted);
        Assert.Equal(KarekodKutuDurumu.Ayrildi, kutu.Durum);
        var baska = await _servis.YeniSatisBaslatAsync();
        await Assert.ThrowsAsync<SatisHatasi>(() => _servis.KarekodlaEkleAsync(baska.Id, Karekod("SN1")));
        _saat.Ilerlet(TimeSpan.FromSeconds(2));
        Assert.True((await gorev.WaitAsync(Bekleme)).SatisTamamlandi);
        Assert.Equal(KarekodKutuDurumu.Satildi, kutu.Durum);
    }

    [Theory]
    [InlineData(SimulatorDurumu.Ret)]
    [InlineData(SimulatorDurumu.Cokus)]
    public async Task E08_Kart_Reddedilince_Ya_Da_Pos_Cokunce_Kutu_Stoga_Doner(SimulatorDurumu durum)
    {
        var kutu = KutuEkle("SN1");
        var satis = await KutuluSepetAsync("SN1");
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, durum);

        var sonuc = await _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam).WaitAsync(Bekleme);

        Assert.False(sonuc.Basarili);
        Assert.Equal(KarekodKutuDurumu.Stokta, kutu.Durum);
        Assert.False(Assert.Single(satis.Kalemler).KutuAyrildi);
        Assert.Equal(5, _parti.Miktar);
    }

    [Fact]
    public async Task E08_Pos_Zaman_Asiminda_Kutu_Stoga_Doner_Ve_Nakitle_Satilabilir()
    {
        var kutu = KutuEkle("SN1");
        var satis = await KutuluSepetAsync("SN1");
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);
        var gorev = _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam);

        _saat.Ilerlet(ZamanAsimliPosServisi.VarsayilanZamanAsimi);
        var sonuc = await gorev.WaitAsync(Bekleme);

        Assert.Equal(PosSonucTuru.ZamanAsimi, sonuc.PosSonucu);
        Assert.Equal(KarekodKutuDurumu.Stokta, kutu.Durum);
        Assert.True((await _servis.OdemeAlAsync(satis.Id, OdemeTipi.Nakit, satis.Toplam)).SatisTamamlandi);
        Assert.Equal(KarekodKutuDurumu.Satildi, kutu.Durum);
    }

    [Fact]
    public async Task E08_Kasiyer_Kart_Beklemeyi_Iptal_Edince_Kutu_Stoga_Doner()
    {
        var kutu = KutuEkle("SN1");
        var satis = await KutuluSepetAsync("SN1");
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);
        using var iptal = new CancellationTokenSource();
        var gorev = _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam, iptal.Token);

        await iptal.CancelAsync();
        await gorev.WaitAsync(Bekleme);

        Assert.Equal(KarekodKutuDurumu.Stokta, kutu.Durum);
    }

    [Theory]
    [InlineData(OdemeTipi.Kart)]
    [InlineData(OdemeTipi.Nakit)]
    public async Task E08_Kutu_Arada_Baska_Satista_Kullanildiysa_Sepetten_Cikarilir_Ve_Odeme_Alinmaz(OdemeTipi tip)
    {
        var alinan = KutuEkle("SN1");
        var digeri = KutuEkle("SN2");
        var satis = await KutuluSepetAsync("SN1", "SN2");
        alinan.SatisaCik(Baslangic);

        var hata = await Assert.ThrowsAsync<KutuBaskaSatistaHatasi>(() => _servis.OdemeAlAsync(satis.Id, tip, satis.Toplam));

        Assert.StartsWith("Bu kutu az önce başka bir satışta kullanıldı, sepetten çıkarıldı", hata.Message);
        Assert.Contains("Rafta başka kutu varsa onu okutun", hata.Message);
        Assert.True(hata.SepettenCikarildi);
        Assert.Equal(digeri.Id, Assert.Single(satis.Kalemler).KarekodKutuId);
        Assert.Equal(150m, satis.Toplam);
        Assert.Empty(satis.Odemeler);
        Assert.True(satis.AcikMi);
        Assert.Equal(KarekodKutuDurumu.Stokta, digeri.Durum);
        Assert.Equal(5, _parti.Miktar);
    }

    [Fact]
    public async Task E08_Sepetten_Cikarilan_Kutudan_Sonra_Kalan_Sepet_Odenip_Tamamlanir()
    {
        var alinan = KutuEkle("SN1");
        var digeri = KutuEkle("SN2");
        var satis = await KutuluSepetAsync("SN1", "SN2");
        alinan.SatisaCik(Baslangic);
        await Assert.ThrowsAsync<KutuBaskaSatistaHatasi>(() => _servis.OdemeAlAsync(satis.Id, OdemeTipi.Nakit, satis.Toplam));

        var sonuc = await _servis.OdemeAlAsync(satis.Id, OdemeTipi.Nakit, satis.Toplam);

        Assert.True(sonuc.SatisTamamlandi);
        Assert.Equal(KarekodKutuDurumu.Satildi, digeri.Durum);
        Assert.Equal(4, _parti.Miktar);
    }

    [Fact]
    public async Task E08_Ayni_Kutuyla_Iki_Sepet_Ayni_Anda_Odenince_Biri_Tamamlanir_Digeri_Reddedilir()
    {
        var kutu = KutuEkle("SN1");
        var birinci = await KutuluSepetAsync("SN1");
        var ikinci = await KutuluSepetAsync("SN1");

        var sonuclar = await Task.WhenAll(
            Yakala(() => _servis.OdemeAlAsync(birinci.Id, OdemeTipi.Nakit, birinci.Toplam)),
            Yakala(() => _servis.OdemeAlAsync(ikinci.Id, OdemeTipi.Nakit, ikinci.Toplam)));

        Assert.Single(sonuclar, s => s is OdemeSonucu { SatisTamamlandi: true });
        Assert.Single(sonuclar, s => s is KutuBaskaSatistaHatasi);
        Assert.Equal(KarekodKutuDurumu.Satildi, kutu.Durum);
        Assert.Equal(4, _parti.Miktar);
    }

    [Fact]
    public void Kutu_Durum_Gecisleri_Kurala_Uyar()
    {
        var kutu = KutuEkle("SN1");

        kutu.Ayir(Baslangic);
        Assert.Throws<InvalidOperationException>(() => kutu.Ayir(Baslangic));
        kutu.AyirmayiBirak(Baslangic);
        Assert.True(kutu.StoktaMi);
        Assert.Throws<InvalidOperationException>(() => kutu.AyirmayiBirak(Baslangic));
        kutu.Ayir(Baslangic);
        kutu.SatisaCik(Baslangic);
        Assert.Equal(KarekodKutuDurumu.Satildi, kutu.Durum);
        Assert.Throws<InvalidOperationException>(() => kutu.Ayir(Baslangic));
    }

    private static async Task<object> Yakala(Func<Task<OdemeSonucu>> is_)
    {
        try
        {
            return await is_();
        }
        catch (Exception hata)
        {
            return hata;
        }
    }
}
