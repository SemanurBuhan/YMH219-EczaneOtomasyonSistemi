using System.Text.RegularExpressions;
using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.DisSistemler;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Satislar;

public class YarimSatisServisiTestleri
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
    private readonly SahteAskidakiKutuRepository _askidakiler;
    private readonly SahteDenetimKaydedici _denetim = new();
    private readonly OturumYoneticisi _oturum;
    private readonly SatisServisi _satisServisi;
    private readonly IlacDisiUrun _urun;
    private readonly StokPartisi _parti;

    public YarimSatisServisiTestleri()
    {
        _ayarlar.YanitGecikmesi = TimeSpan.Zero;
        _kutular = new SahteKarekodKutuRepository(_stok);
        _askidakiler = new SahteAskidakiKutuRepository(_stok, _satislar);
        _oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        var cozucu = new KarekodCozucu();
        var pos = new ZamanAsimliPosServisi(new PosSimulatoru(_ayarlar, _saat), _saat);
        _satisServisi = new SatisServisi(_satislar, _urunler, _stok, _kutular, new StokServisi(_urunler, _stok, cozucu, _saat), cozucu, pos,
            new OturumYetkiDenetleyicisi(_oturum), _oturum, _saat, _denetim);
        _urun = new IlacDisiUrun("Bepanthen Krem 30 g", new Barkod("8699504010015"), 150m, 20, 0, UrunKategorisi.Diger);
        _urunler.Urunler.Add(_urun);
        _parti = new StokPartisi(_urun.Id, "LOT1", new DateOnly(2027, 12, 31), 10, 90m, new DateTime(2026, 1, 1));
        _stok.Partiler.Add(_parti);
    }

    private YarimSatisServisi ServisKur(IOturum oturum) => new(_satislar, _kutular, _askidakiler, oturum, _saat, _denetim);

    private YarimSatisServisi Servis => ServisKur(_oturum);

    private static string Karekod(string seri) => $"01{Gtin14}1727123110LOT1{GS}21{seri}";

    private KarekodKutu KutuEkle(string seri)
    {
        var kutu = new KarekodKutu(_urun.Barkod, seri, "LOT1", new DateOnly(2027, 12, 31), _parti.Id);
        _stok.Kutular.Add(kutu);
        return kutu;
    }

    private async Task<Satis> KismiKartOdemeliSatisAsync(string seri, decimal kartTutari = 100m)
    {
        var satis = await _satisServisi.YeniSatisBaslatAsync();
        await _satisServisi.KarekodlaEkleAsync(satis.Id, Karekod(seri));
        var sonuc = await _satisServisi.OdemeAlAsync(satis.Id, OdemeTipi.Kart, kartTutari).WaitAsync(Bekleme);
        Assert.True(sonuc.Basarili);
        Assert.False(sonuc.SatisTamamlandi);
        return satis;
    }

    [Fact]
    public async Task E11_14_Dakika_59_Saniye_Hareketsiz_Satisin_Kutusu_Birakilmaz()
    {
        var kutu = KutuEkle("SN1");
        var satis = await KismiKartOdemeliSatisAsync("SN1");
        Assert.Equal(KarekodKutuDurumu.Ayrildi, kutu.Durum);

        _saat.Ilerlet(TimeSpan.FromMinutes(14) + TimeSpan.FromSeconds(59));
        var sonuc = await Servis.AskidakiKutulariBirakAsync();

        Assert.False(sonuc.KutuBirakildiMi);
        Assert.Equal(KarekodKutuDurumu.Ayrildi, kutu.Durum);
        Assert.True(Assert.Single(satis.Kalemler).KutuAyrildi);
    }

    [Fact]
    public async Task E11_15_Dakika_Hareketsiz_Satisin_Kutusu_Birakilir_Kalem_Isareti_Kalkar()
    {
        var kutu = KutuEkle("SN1");
        var satis = await KismiKartOdemeliSatisAsync("SN1");

        _saat.Ilerlet(YarimSatisKurallari.HareketsizlikSuresi);
        var sonuc = await Servis.AskidakiKutulariBirakAsync();

        Assert.Equal(1, sonuc.HareketsizSatistanBirakilan);
        Assert.Equal(0, sonuc.SahipsizBirakilan);
        Assert.Equal([satis.SatisNo], sonuc.SatisNolari);
        Assert.Equal(KarekodKutuDurumu.Stokta, kutu.Durum);
        Assert.False(Assert.Single(satis.Kalemler).KutuAyrildi);
        Assert.True(satis.KutulariBirakildiMi);
    }

    [Fact]
    public async Task E11_Kismi_Kart_Odemesinde_Kutu_Birakilir_Satis_Silinmez_Ve_Listede_Gorunur()
    {
        var kutu = KutuEkle("SN1");
        var satis = await KismiKartOdemeliSatisAsync("SN1", 100m);

        _saat.Ilerlet(YarimSatisKurallari.HareketsizlikSuresi);
        await Servis.AskidakiKutulariBirakAsync();
        var liste = await Servis.YarimKalanSatislariGetirAsync();

        Assert.Equal(KarekodKutuDurumu.Stokta, kutu.Durum);
        Assert.Equal(SatisDurumu.Acik, satis.Durum);
        Assert.Contains(satis, _satislar.Satislar);
        var yarim = Assert.Single(liste);
        Assert.Equal(satis.Id, yarim.SatisId);
        Assert.Equal(100m, yarim.KartlaOdenenTutar);
        Assert.Equal(50m, yarim.KalanTutar);
        Assert.True(yarim.KutulariBirakildi);
        var uyari = YarimKalanSatis.UyariMetni(liste);
        Assert.NotNull(uyari);
        Assert.Contains("kart ₺100,00 alındı", uyari);
        Assert.Contains("rafa bırakıldı", uyari);
        Assert.Contains("POS cihazından iade", uyari);
    }

    [Fact]
    public async Task E11_Kutusu_Birakilan_Satis_Tamamlaninca_Kutu_Yeniden_Ayrilir_Ve_Satilir()
    {
        var kutu = KutuEkle("SN1");
        var satis = await KismiKartOdemeliSatisAsync("SN1", 100m);
        _saat.Ilerlet(YarimSatisKurallari.HareketsizlikSuresi);
        await Servis.AskidakiKutulariBirakAsync();

        var sonuc = await _satisServisi.OdemeAlAsync(satis.Id, OdemeTipi.Nakit, 50m);

        Assert.True(sonuc.SatisTamamlandi);
        Assert.Equal(SatisDurumu.Tamamlandi, satis.Durum);
        Assert.Equal(KarekodKutuDurumu.Satildi, kutu.Durum);
        Assert.Equal(9, _parti.Miktar);
    }

    [Fact]
    public async Task E11_Kutusu_Birakilan_Satis_Tamamlanirken_Kutu_Baska_Satista_Kullanildiysa_Hata_Verilir()
    {
        var kutu = KutuEkle("SN1");
        var satis = await KismiKartOdemeliSatisAsync("SN1", 100m);
        _saat.Ilerlet(YarimSatisKurallari.HareketsizlikSuresi);
        await Servis.AskidakiKutulariBirakAsync();
        var baska = await _satisServisi.YeniSatisBaslatAsync();
        await _satisServisi.KarekodlaEkleAsync(baska.Id, Karekod("SN1"));
        var baskaSonuc = await _satisServisi.OdemeAlAsync(baska.Id, OdemeTipi.Nakit, baska.Toplam);
        Assert.True(baskaSonuc.SatisTamamlandi);

        var hata = await Assert.ThrowsAsync<KutuBaskaSatistaHatasi>(() => _satisServisi.OdemeAlAsync(satis.Id, OdemeTipi.Nakit, 50m));

        Assert.False(hata.SepettenCikarildi);
        Assert.Equal(KarekodKutuDurumu.Satildi, kutu.Durum);
        Assert.True(satis.AcikMi);
    }

    [Fact]
    public async Task E11_Sahipsiz_Ayrilmis_Kutu_Birakilir()
    {
        var kutu = KutuEkle("SN1");
        kutu.Ayir(Baslangic);
        _saat.Ilerlet(TimeSpan.FromMinutes(2));

        var sonuc = await Servis.AskidakiKutulariBirakAsync();

        Assert.Equal(0, sonuc.HareketsizSatistanBirakilan);
        Assert.Equal(1, sonuc.SahipsizBirakilan);
        Assert.Equal(KarekodKutuDurumu.Stokta, kutu.Durum);
    }

    [Fact]
    public async Task E11_Bekleme_Payi_Icindeki_Yeni_Ayrilan_Kutuya_Dokunulmaz()
    {
        var kutu = KutuEkle("SN1");
        kutu.Ayir(Baslangic);
        _saat.Ilerlet(YarimSatisKurallari.SahipsizKutuBeklemePayi - TimeSpan.FromSeconds(1));

        var sonuc = await Servis.AskidakiKutulariBirakAsync();

        Assert.False(sonuc.KutuBirakildiMi);
        Assert.Equal(KarekodKutuDurumu.Ayrildi, kutu.Durum);
    }

    [Fact]
    public async Task E11_Sahibi_Olan_Hareketli_Satistaki_Kutuya_Dokunulmaz()
    {
        var kutu = KutuEkle("SN1");
        var satis = await KismiKartOdemeliSatisAsync("SN1");
        _saat.Ilerlet(TimeSpan.FromMinutes(10));

        var sonuc = await Servis.AskidakiKutulariBirakAsync();

        Assert.False(sonuc.KutuBirakildiMi);
        Assert.Equal(KarekodKutuDurumu.Ayrildi, kutu.Durum);
        Assert.True(Assert.Single(satis.Kalemler).KutuAyrildi);
    }

    [Fact]
    public async Task E11_Uygulama_Acilisinda_Oturum_Yokken_Askidaki_Kutular_Birakilir()
    {
        var sahipsiz = KutuEkle("SN1");
        sahipsiz.Ayir(Baslangic);
        var sahipli = KutuEkle("SN2");
        var satis = await KismiKartOdemeliSatisAsync("SN2");
        _saat.Ilerlet(TimeSpan.FromMinutes(20));

        var sonuc = await ServisKur(new OturumYoneticisi()).AskidakiKutulariBirakAsync();

        Assert.Equal(1, sonuc.HareketsizSatistanBirakilan);
        Assert.Equal(1, sonuc.SahipsizBirakilan);
        Assert.Equal(KarekodKutuDurumu.Stokta, sahipsiz.Durum);
        Assert.Equal(KarekodKutuDurumu.Stokta, sahipli.Durum);
        Assert.True(satis.AcikMi);
    }

    [Fact]
    public async Task E11_Oturum_Yokken_Yarim_Kalan_Satis_Listesi_Bos_Doner()
    {
        KutuEkle("SN1");
        await KismiKartOdemeliSatisAsync("SN1");

        var liste = await ServisKur(new OturumYoneticisi()).YarimKalanSatislariGetirAsync();

        Assert.Empty(liste);
    }

    [Fact]
    public async Task E11_Satis_Iptal_Edilince_Ayrilmis_Kutular_Stoga_Doner()
    {
        var kutu = KutuEkle("SN1");
        var satis = await _satisServisi.YeniSatisBaslatAsync();
        var kalem = await _satisServisi.KarekodlaEkleAsync(satis.Id, Karekod("SN1"));
        kutu.Ayir(_saat.GetUtcNow().UtcDateTime);
        satis.KutuAyriminiIsaretle(kalem.Id, true);

        await _satisServisi.IptalEtAsync(satis.Id);

        Assert.Equal(KarekodKutuDurumu.Stokta, kutu.Durum);
        Assert.False(kalem.KutuAyrildi);
        Assert.Equal(SatisDurumu.IptalEdildi, satis.Durum);
    }

    [Fact]
    public async Task E11_Kutu_Birakilinca_Denetim_Kaydi_Sistem_Adina_Yazilir()
    {
        KutuEkle("SN1");
        var satis = await KismiKartOdemeliSatisAsync("SN1");
        _denetim.Kayitlar.Clear();
        _saat.Ilerlet(YarimSatisKurallari.HareketsizlikSuresi);

        await Servis.AskidakiKutulariBirakAsync();

        var kayit = Assert.Single(_denetim.Kayitlar);
        Assert.Equal(DenetimIslemi.AskidakiKutularBirakildi, kayit.Islem);
        Assert.Equal(YarimSatisServisi.SistemKullaniciAdi, kayit.KullaniciAdi);
        Assert.Contains(satis.SatisNo, kayit.Aciklama);
    }

    [Fact]
    public async Task E11_Birakilacak_Kutu_Yoksa_Denetim_Kaydi_Yazilmaz()
    {
        KutuEkle("SN1");
        await KismiKartOdemeliSatisAsync("SN1");
        _denetim.Kayitlar.Clear();
        _saat.Ilerlet(TimeSpan.FromMinutes(5));

        var sonuc = await Servis.AskidakiKutulariBirakAsync();

        Assert.False(sonuc.KutuBirakildiMi);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task E11_Kalfa_Yalnizca_Kendi_Yarim_Satisini_Gorur_Eczaci_Hepsini_Muhasebeci_Hicbirini()
    {
        var kalfa = KimlikYardimcisi.OturumAc(Rol.Kalfa, "kalfa.bir");
        var baskasi = Guid.NewGuid();
        var kendi = YarimSatisOlustur(kalfa.KullaniciId!.Value, "S1");
        var yabanci = YarimSatisOlustur(baskasi, "S2");
        _satislar.Satislar.AddRange([kendi, yabanci]);

        var kalfaListesi = await ServisKur(kalfa).YarimKalanSatislariGetirAsync();
        var eczaciListesi = await ServisKur(KimlikYardimcisi.OturumAc(Rol.Eczaci, "eczaci.bir")).YarimKalanSatislariGetirAsync();
        var muhasebeciListesi = await ServisKur(KimlikYardimcisi.OturumAc(Rol.Muhasebeci, "muhasebe.bir")).YarimKalanSatislariGetirAsync();

        Assert.Equal(kendi.Id, Assert.Single(kalfaListesi).SatisId);
        Assert.Equal(2, eczaciListesi.Count);
        Assert.Empty(muhasebeciListesi);
    }

    private Satis YarimSatisOlustur(Guid kullaniciId, string no)
    {
        var satis = new Satis(no, Baslangic, kullaniciId);
        satis.KalemEkle(_urun.Id, _urun.Ad, 1, 150m, 20);
        return satis;
    }

    [Fact]
    public void E11_Uyari_Metni_Liste_Bosken_Null_Doner()
    {
        Assert.Null(YarimKalanSatis.UyariMetni([]));
    }

    [Fact]
    public void E11_Uyari_Metni_Parayi_Turk_Lirasi_Bicimiyle_Yazar()
    {
        var satis = new Satis("S1", Baslangic, Guid.NewGuid());
        satis.KalemEkle(_urun.Id, _urun.Ad, 1, 1234.56m, 20);
        satis.OdemeEkle(OdemeTipi.Kart, 1000m, Baslangic, "ONAY");

        var uyari = YarimKalanSatis.UyariMetni([YarimKalanSatis.Olustur(satis)]);

        Assert.NotNull(uyari);
        Assert.Contains("₺1.234,56", uyari);
        Assert.Contains("kart ₺1.000,00 alındı", uyari);
    }

    [Fact]
    public void F40_Yarim_Satis_Suresi_Yalnizca_YarimSatisKurallari_Icinde_Tanimlidir()
    {
        var kok = new DirectoryInfo(AppContext.BaseDirectory);
        while (kok is not null && !File.Exists(Path.Combine(kok.FullName, "Liganta.sln")))
        {
            kok = kok.Parent;
        }
        Assert.NotNull(kok);
        var desen = new Regex(@"FromMinutes\(\s*15\s*\)|new TimeSpan\(\s*0\s*,\s*15\s*,|FromSeconds\(\s*900\s*\)|FromMilliseconds\(\s*900000\s*\)|TimeSpan\.Parse\(""00:15", RegexOptions.Compiled);
        var ayirici = Path.DirectorySeparatorChar;

        var ihlaller = new[] { "Liganta.Core", "Liganta.UI", "Liganta.Data" }
            .Select(p => Path.Combine(kok.FullName, p))
            .Where(Directory.Exists)
            .SelectMany(p => Directory.EnumerateFiles(p, "*.cs", SearchOption.AllDirectories))
            .Where(d => !d.Contains($"{ayirici}obj{ayirici}") && !d.Contains($"{ayirici}bin{ayirici}"))
            .Where(d => Path.GetFileName(d) != "YarimSatisKurallari.cs")
            .SelectMany(d => File.ReadLines(d).Select((satir, i) => (Dosya: Path.GetFileName(d), No: i + 1, Satir: satir)))
            .Where(s => desen.IsMatch(s.Satir))
            .Select(s => $"{s.Dosya}:{s.No}: {s.Satir.Trim()}")
            .ToList();

        Assert.True(ihlaller.Count == 0, "15 dakika yalnızca YarimSatisKurallari içinde tanımlanmalı:\n" + string.Join("\n", ihlaller));
        Assert.Equal(TimeSpan.FromMinutes(15), YarimSatisKurallari.HareketsizlikSuresi);
    }
}
