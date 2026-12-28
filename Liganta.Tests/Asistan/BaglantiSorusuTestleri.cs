using Liganta.Core.Arayuzler;
using Liganta.Core.Asistan;
using Liganta.Core.DisSistemler;
using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Asistan;

public class BaglantiSorusuTestleri
{
    private readonly SahteSohbetIstemcisi _istemci = new();
    private readonly AsistanSohbeti _sohbet = new();
    private readonly SahteBaglantiKaynagi _baglantilar = new();

    private AsistanServisi Servis(Rol rol = Rol.Eczaci, bool yapayZeka = true) =>
        new(yapayZeka ? _istemci : null, new SahteAsistanSorgulari(), new SabitSaat(new DateTime(2026, 12, 28, 9, 0, 0)),
            new OturumYetkiDenetleyicisi(KimlikYardimcisi.OturumAc(rol)), baglantilar: _baglantilar);

    [Theory]
    [InlineData("medula çalışıyor mu", "Evet, MEDULA bağlı.")]
    [InlineData("MEDULA bağlı mı?", "Evet, MEDULA bağlı.")]
    [InlineData("its çalışıyor mu", "Evet, İTS bağlı.")]
    [InlineData("İTS'ye bağlı mıyız", "Evet, İTS bağlı.")]
    [InlineData("pos bağlı mı", "Evet, POS bağlı.")]
    [InlineData("medula bağlantısı nasıl", "Evet, MEDULA bağlı.")]
    [InlineData("its durumu nedir", "Evet, İTS bağlı.")]
    public async Task Bagliyken_Durumu_Program_Soyler(string soru, string beklenen)
    {
        var yanit = await Servis().SorAsync(soru, _sohbet);

        Assert.Equal(beklenen, yanit.Metin);
        Assert.Equal(YanitKaynagi.ProgramKayitlari, yanit.Kaynak);
        Assert.Equal(0, _istemci.CagriSayisi);
    }

    [Theory]
    [InlineData("medula çalışıyor mu", SimulatorDurumu.Cokus, "Hayır, MEDULA'ya şu an bağlantı yok. Reçete karşılamaya devam edebilirsiniz; bağlantı gelince bekleyen reçeteler kendiliğinden gönderilir.")]
    [InlineData("medula çöktü mü", SimulatorDurumu.Cokus, "Hayır, MEDULA'ya şu an bağlantı yok. Reçete karşılamaya devam edebilirsiniz; bağlantı gelince bekleyen reçeteler kendiliğinden gönderilir.")]
    [InlineData("medula bağlı mı", SimulatorDurumu.Kilitlenme, "Hayır, MEDULA şu an yanıt vermiyor. Reçete karşılamaya devam edebilirsiniz; bağlantı gelince bekleyen reçeteler kendiliğinden gönderilir.")]
    [InlineData("medula bağlı mı", SimulatorDurumu.Ret, "Evet, MEDULA bağlı ama işlemleri reddediyor.")]
    [InlineData("its çalışıyor mu", SimulatorDurumu.Cokus, "Hayır, İTS'ye şu an bağlantı yok.")]
    [InlineData("its çalışıyor mu", SimulatorDurumu.Kilitlenme, "Hayır, İTS şu an yanıt vermiyor.")]
    [InlineData("pos bağlı mı", SimulatorDurumu.Cokus, "Hayır, POS'a şu an bağlantı yok.")]
    public async Task E20_Kopukken_Internet_Olmadan_Da_Dogru_Durum_Soylenir(string soru, SimulatorDurumu durum, string beklenen)
    {
        _baglantilar.Hepsi(durum);

        var yanit = await Servis(yapayZeka: false).SorAsync(soru, _sohbet);

        Assert.Equal(beklenen, yanit.Metin);
    }

    [Theory]
    [InlineData("bağlantılar nasıl")]
    [InlineData("bağlantı var mı")]
    [InlineData("medula ve its çalışıyor mu")]
    public async Task Genel_Soruda_Uc_Baglanti_Birden_Yazilir(string soru)
    {
        _baglantilar.Ayarla(DisSistemTuru.Medula, SimulatorDurumu.Cokus);
        _baglantilar.Ayarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);

        var yanit = await Servis().SorAsync(soru, _sohbet);

        Assert.Equal(["MEDULA: bağlantı yok", "İTS: bağlı", "POS: yanıt vermiyor"], yanit.Maddeler);
        Assert.Equal(BaglantiMesaji.MedulaYokMetni, yanit.Not);
        Assert.Equal(0, _istemci.CagriSayisi);
    }

    [Fact]
    public async Task Uc_Baglanti_Da_Calisiyorsa_Not_Yazilmaz()
    {
        var yanit = await Servis().SorAsync("bağlantılar nasıl", _sohbet);

        Assert.Equal("Bütün bağlantılar çalışıyor:", yanit.Metin);
        Assert.Equal(["MEDULA: bağlı", "İTS: bağlı", "POS: bağlı"], yanit.Maddeler);
        Assert.Null(yanit.Not);
    }

    [Theory]
    [InlineData(Rol.Eczaci)]
    [InlineData(Rol.Kalfa)]
    [InlineData(Rol.Muhasebeci)]
    public async Task Butun_Roller_Baglantiyi_Sorabilir(Rol rol)
    {
        var yanit = await Servis(rol).SorAsync("pos bağlı mı", _sohbet);

        Assert.Equal("Evet, POS bağlı.", yanit.Metin);
    }

    [Theory]
    [InlineData("medula nedir", "MEDULA")]
    [InlineData("its nedir", "İTS")]
    public async Task Tanim_Sorusu_Sozlukten_Gelir(string soru, string baslangic)
    {
        var yanit = await Servis().SorAsync(soru, _sohbet);

        Assert.Equal(YanitKaynagi.Sozluk, yanit.Kaynak);
        Assert.StartsWith(baslangic, yanit.Metin, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("medula çökerse ne yapmalıyım")]
    [InlineData("medula yanıt vermezse ne yapacağım")]
    public async Task E05_Ne_Yapmaliyim_Sorusu_Rehberden_Gelir(string soru)
    {
        var yanit = await Servis(yapayZeka: false).SorAsync(soru, _sohbet);

        Assert.True(yanit.Numarali);
        Assert.Contains("giden kutusunda bekler", yanit.Metin, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("medula'ya reçete nasıl gönderilir")]
    [InlineData("medulada bekleyen reçete durumu")]
    [InlineData("medula nasıl çalışır")]
    [InlineData("posta geldi mi")]
    [InlineData("internet bağlantısı var mı")]
    [InlineData("demo panelinden medula durumu değiştirme")]
    [InlineData("eczane saat kaçta açık mı")]
    public void Baska_Sorular_Baglanti_Sorgusuna_Gitmez(string soru) =>
        Assert.Null(BaglantiSorusu.Eslestir(soru));

    [Fact]
    public async Task Yapay_Zeka_Sorguyu_Secerse_Cevabi_Yine_Program_Verir()
    {
        _baglantilar.Ayarla(DisSistemTuru.Its, SimulatorDurumu.Cokus);
        _istemci.Yanit("{\"tur\":\"sorgu\",\"sorgu\":\"BaglantiDurumu\",\"urun\":\"İTS\",\"yanit\":\"Evet, çalışıyor.\"}");

        var yanit = await Servis().SorAsync("ilaç kutularını izleyen sistem şu an iyi mi", _sohbet);

        Assert.Equal("Hayır, İTS'ye şu an bağlantı yok.", yanit.Metin);
        Assert.Contains("- BaglantiDurumu:", _istemci.TumMetin, StringComparison.Ordinal);
    }

    private sealed class SahteBaglantiKaynagi : IBaglantiKaynagi
    {
        private readonly Dictionary<DisSistemTuru, SimulatorDurumu> _durumlar = new()
        {
            [DisSistemTuru.Medula] = SimulatorDurumu.Onay,
            [DisSistemTuru.Its] = SimulatorDurumu.Onay,
            [DisSistemTuru.Pos] = SimulatorDurumu.Onay
        };

        public IReadOnlyList<BaglantiBilgisi> Baglantilar =>
            _durumlar.Select(d => new BaglantiBilgisi(d.Key, BaglantiBilgisi.HalBelirle(d.Value))).ToList();

        public void Ayarla(DisSistemTuru sistem, SimulatorDurumu durum) => _durumlar[sistem] = durum;

        public void Hepsi(SimulatorDurumu durum)
        {
            foreach (var sistem in _durumlar.Keys.ToList())
            {
                _durumlar[sistem] = durum;
            }
        }
    }
}
