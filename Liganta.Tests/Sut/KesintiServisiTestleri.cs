using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Sut;

public class KesintiServisiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Bugun = new(2026, 12, 22);
    private const string StripGerekcesi = "Kan şekeri stribi miktarı rapordaki ölçüm sayısını aştı.";

    private readonly SahteKesintiRepository _depo = new();
    private readonly SahteDenetimKaydedici _denetim = new();

    public KesintiServisiTestleri()
    {
        _depo.Kurallar.AddRange(RiskliGrupKurallari.Olustur(new DateOnly(2026, 1, 1), Simdi));
        _depo.Receteler["K7M2Q9X"] = Guid.NewGuid();
    }

    private KesintiServisi Servis(Rol rol = Rol.Muhasebeci)
    {
        var oturum = KimlikYardimcisi.OturumAc(rol);
        return new KesintiServisi(_depo, new OturumYetkiDenetleyicisi(oturum), oturum, new SabitSaat(Simdi), _denetim);
    }

    private Guid KuralId(string kod) => _depo.Kurallar.Single(k => k.Kod == kod).Id;

    [Fact]
    public async Task E03_Kesinti_Recete_Ve_Kuralla_Kaydedilir_Denetime_Yazilir()
    {
        var kayit = await Servis().KaydetAsync(new KesintiGirdisi(Bugun.AddDays(-5), 245.60m, StripGerekcesi, "k7m2q9x", KuralId("STRIP-MIKTAR")));

        Assert.Equal(_depo.Receteler["K7M2Q9X"], kayit.ReceteId);
        Assert.Equal(245.60m, kayit.Tutar);
        Assert.Equal(1, _depo.KaydetmeSayisi);
        Assert.Contains(_denetim.Kayitlar, k => k.Islem == DenetimIslemi.KesintiKaydedildi && k.Aciklama!.Contains("stribi"));
        var satir = Assert.Single(await Servis().SonKesintileriGetirAsync());
        Assert.Equal("STRIP-MIKTAR", satir.IlgiliKuralKodu);
        Assert.Equal("K7M2Q9X", satir.EReceteNo);
    }

    [Fact]
    public async Task E03_Tek_Kesintide_Oneri_Cikmaz_Ayni_Gerekce_Tekrarlaninca_Cikar()
    {
        var servis = Servis();
        await servis.KaydetAsync(new KesintiGirdisi(new DateOnly(2026, 11, 4), 120m, StripGerekcesi, null, KuralId("STRIP-MIKTAR")));
        Assert.Empty(await servis.OnerileriGetirAsync());

        await servis.KaydetAsync(new KesintiGirdisi(new DateOnly(2026, 11, 19), 98.40m, "KAN ŞEKERİ STRİBİ MİKTARI, rapordaki ölçüm sayısını aştı (2. kez)", null, KuralId("STRIP-MIKTAR")));
        var oneri = Assert.Single(await servis.OnerileriGetirAsync());

        Assert.Equal(2, oneri.Sayi);
        Assert.Equal(218.40m, oneri.ToplamTutar);
        Assert.Equal("STRIP-MIKTAR", oneri.KuralKodu);
        Assert.StartsWith("Kasım 2026 döneminde 2 reçete aynı gerekçeyle kesildi", oneri.Ozet);
        Assert.Contains("STRIP-MIKTAR kuralı bu kesintileri önleyemedi", oneri.Oneri);
        Assert.Equal(2, oneri.Kesintiler.Count);
    }

    [Fact]
    public async Task E03_Kurali_Olmayan_Tekrarlayan_Gerekce_Icin_Kural_Tipi_Onerilir()
    {
        var servis = Servis(Rol.Eczaci);
        await servis.KaydetAsync(new KesintiGirdisi(new DateOnly(2026, 10, 2), 60m, "Raporun süresi dolmuş, rapor geçersiz"));
        await servis.KaydetAsync(new KesintiGirdisi(new DateOnly(2026, 12, 1), 75m, "raporun süresi dolmuş; rapor geçersiz"));

        var oneri = Assert.Single(await servis.OnerileriGetirAsync());

        Assert.Null(oneri.KuralKodu);
        Assert.Equal("Bu gerekçeyi yakalayan bir kural yok. Bir rapor geçerlilik süresi kuralı eklemeyi öneriyoruz.", oneri.Oneri);
        Assert.StartsWith("Ekim - Aralık 2026 döneminde 2 reçete", oneri.Ozet);
    }

    [Fact]
    public async Task E03_Farkli_Gerekceler_Ve_180_Gunden_Eski_Kesintiler_Oneri_Cikarmaz()
    {
        var servis = Servis();
        await servis.KaydetAsync(new KesintiGirdisi(Bugun.AddDays(-200), 50m, StripGerekcesi));
        await servis.KaydetAsync(new KesintiGirdisi(Bugun.AddDays(-10), 50m, StripGerekcesi));
        await servis.KaydetAsync(new KesintiGirdisi(Bugun.AddDays(-9), 50m, "Uzman hekim raporu yok"));

        Assert.Empty(await servis.OnerileriGetirAsync());
    }

    [Theory]
    [InlineData(StripGerekcesi, "kan şekeri stribi miktarı rapordaki ölçüm sayısını aştı (2. kez)", true)]
    [InlineData(StripGerekcesi, "Uzman hekim raporu yok", false)]
    [InlineData("Doz fazla", "Doz fazla verilmiş, raporda yazan dozu aşıyor", false)]
    [InlineData("", "", false)]
    public void Ayni_Gerekce_Kucuk_Yazim_Farklarina_Ragmen_Taninir(string a, string b, bool ayni) =>
        Assert.Equal(ayni, KesintiServisi.AyniGerekceMi(a, b));

    [Theory]
    [InlineData("Kan Şekeri Stribi: miktar 300'ü aştı!", "kan sekeri stribi miktar u asti")]
    [InlineData("  DOZ   fazla  ", "doz fazla")]
    [InlineData("123 ...", "")]
    public void Gerekce_Anahtari_Harf_Buyuklugu_Noktalama_Ve_Sayidan_Bagimsizdir(string gerekce, string beklenen) =>
        Assert.Equal(beklenen, KesintiServisi.GerekceAnahtari(gerekce));

    [Fact]
    public async Task Gelecek_Tarih_Bilinmeyen_Recete_Kisa_Gerekce_Ve_Sifir_Tutar_Kaydedilmez()
    {
        var servis = Servis();

        await Assert.ThrowsAsync<SutHatasi>(() => servis.KaydetAsync(new KesintiGirdisi(Bugun.AddDays(1), 10m, StripGerekcesi)));
        var recete = await Assert.ThrowsAsync<SutHatasi>(() => servis.KaydetAsync(new KesintiGirdisi(Bugun, 10m, StripGerekcesi, "YOK1234")));
        Assert.Contains("YOK1234", recete.Message);
        await Assert.ThrowsAsync<SutHatasi>(() => servis.KaydetAsync(new KesintiGirdisi(Bugun, 10m, "kısa")));
        await Assert.ThrowsAsync<SutHatasi>(() => servis.KaydetAsync(new KesintiGirdisi(Bugun, 0m, StripGerekcesi)));
        await Assert.ThrowsAsync<SutHatasi>(() => servis.KaydetAsync(new KesintiGirdisi(Bugun, 10m, StripGerekcesi, null, Guid.NewGuid())));
        Assert.Empty(_depo.Kayitlar);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task Kalfa_Kesinti_Giremez_Ve_Goremez()
    {
        var kalfa = Servis(Rol.Kalfa);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => kalfa.KaydetAsync(new KesintiGirdisi(Bugun, 10m, StripGerekcesi)));
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => kalfa.OnerileriGetirAsync());
        Assert.Empty(_depo.Kayitlar);
    }
}
