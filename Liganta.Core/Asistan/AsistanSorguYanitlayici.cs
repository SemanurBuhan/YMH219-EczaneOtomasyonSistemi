using System.Globalization;
using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Sut.Takip;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Asistan;

public sealed class AsistanSorguYanitlayici
{
    public const int ListeSiniri = 5;

    public const int MiadGunu = 60;

    public const int SutKararGunu = 30;

    public const string BulunamadiMetni = "Bunu programın kayıtlarında bulamadım.";

    public const string YetkiYokMetni = "Bu bilgiyi görme yetkiniz yok. Gerekirse eczacıdan isteyin.";

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IAsistanSorgulari _sorgular;
    private readonly TimeProvider _saat;
    private readonly IYetkiDenetleyici? _yetki;
    private readonly SutOzetDeposu? _ozetler;
    private readonly IBaglantiKaynagi? _baglantilar;

    public AsistanSorguYanitlayici(IAsistanSorgulari sorgular, TimeProvider saat, IYetkiDenetleyici? yetki = null, SutOzetDeposu? ozetler = null, IBaglantiKaynagi? baglantilar = null)
    {
        ArgumentNullException.ThrowIfNull(sorgular);
        ArgumentNullException.ThrowIfNull(saat);
        _sorgular = sorgular;
        _saat = saat;
        _yetki = yetki;
        _ozetler = ozetler;
        _baglantilar = baglantilar;
    }

    public static IReadOnlyList<Yetki> GerekliYetkiler(HazirSorgu sorgu) => sorgu switch
    {
        HazirSorgu.StokDurumu or HazirSorgu.KritikStok or HazirSorgu.MiadiYaklasan => [Yetki.StokGoruntuleme],
        HazirSorgu.BugunkuSatis or HazirSorgu.DonemSatisi => [Yetki.Satis, Yetki.Raporlar, Yetki.KasaRaporlari],
        HazirSorgu.EnCokSatanlar => [Yetki.Raporlar, Yetki.SiparisOnerisi, Yetki.Satis],
        HazirSorgu.ReceteSayisi or HazirSorgu.GidenKutusu => [Yetki.ReceteKarsilama, Yetki.Raporlar],
        HazirSorgu.HastaSayisi => [Yetki.Hastalar, Yetki.CariVeVeresiye],
        HazirSorgu.VeresiyeToplami => [Yetki.CariVeVeresiye],
        HazirSorgu.SutDegisiklikleri => [Yetki.SutTakibi],
        HazirSorgu.BaglantiDurumu => [],
        _ => [Yetki.Raporlar]
    };

    public bool YetkisiVarMi(HazirSorgu sorgu) =>
        _yetki is null || GerekliYetkiler(sorgu) is not { Count: > 0 } gerekenler || gerekenler.Any(_yetki.YetkisiVarMi);

    public async Task<AsistanYaniti> YanitlaAsync(SorguIstegi istek, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(istek);
        if (!YetkisiVarMi(istek.Sorgu))
        {
            return new AsistanYaniti(YetkiYokMetni, YanitKaynagi.ProgramKayitlari);
        }
        return istek.Sorgu switch
        {
            HazirSorgu.StokDurumu => await StokDurumuAsync(istek.Urun, iptal),
            HazirSorgu.KritikStok => await KritikStokAsync(iptal),
            HazirSorgu.MiadiYaklasan => await MiadAsync(istek.GunSayisi(MiadGunu), iptal),
            HazirSorgu.BugunkuSatis => await SatisAsync(1, iptal),
            HazirSorgu.DonemSatisi => await SatisAsync(istek.GunSayisi(7), iptal),
            HazirSorgu.EnCokSatanlar => await EnCokSatanlarAsync(istek.GunSayisi(30), iptal),
            HazirSorgu.ReceteSayisi => await ReceteAsync(istek.GunSayisi(1), iptal),
            HazirSorgu.GidenKutusu => await GidenKutusuAsync(iptal),
            HazirSorgu.HastaSayisi => await HastaAsync(iptal),
            HazirSorgu.VeresiyeToplami => await VeresiyeAsync(iptal),
            HazirSorgu.SutDegisiklikleri => await SutDegisiklikleriAsync(iptal),
            HazirSorgu.BaglantiDurumu => BaglantiMesaji.Yanit(_baglantilar?.Baglantilar ?? [], istek.Sistem),
            _ => Bulunamadi(null)
        };
    }

    private (DateTime Bas, DateTime Bit) Aralik(int gun)
    {
        var bugun = TurkiyeSaati.Bugun(_saat);
        return (TurkiyeSaati.GunBaslangiciUtc(bugun.AddDays(1 - gun)), TurkiyeSaati.GunBaslangiciUtc(bugun.AddDays(1)));
    }

    private static string DonemMetni(int gun) => gun == 1 ? "Bugün" : $"Son {gun} günde";

    private async Task<AsistanYaniti> StokDurumuAsync(string? urun, CancellationToken iptal)
    {
        var aranan = (urun ?? string.Empty).Trim();
        if (aranan.Length < 2)
        {
            return new AsistanYaniti("Hangi ürünün stoğunu soruyorsunuz? Ürünün adını yazın; örneğin “Parol stoğu kaç?”", YanitKaynagi.ProgramKayitlari, hedef: ProgramEkrani.StokVeUrunler);
        }
        var satirlar = await _sorgular.UrunStokAraAsync(aranan, ListeSiniri + 1, iptal);
        if (satirlar.Count == 0)
        {
            return Bulunamadi($"“{aranan}” adında bir ürünü stok kayıtlarında bulamadım. Adı farklı yazılmış olabilir; Stok ve ürünler ekranında arayabilirsiniz.");
        }
        if (satirlar.Count == 1)
        {
            var tek = satirlar[0];
            var kritik = tek.KritikMi ? $" Kritik seviye {tek.KritikSeviye} kutu; sipariş vermeniz iyi olur." : string.Empty;
            return new AsistanYaniti($"{tek.Ad} stokta {tek.Kutu} kutu var.{kritik}", YanitKaynagi.ProgramKayitlari, hedef: ProgramEkrani.StokVeUrunler);
        }
        var gosterilen = satirlar.Take(ListeSiniri).ToList();
        var fazla = satirlar.Count > ListeSiniri ? $" İlk {ListeSiniri} tanesi:" : string.Empty;
        return new AsistanYaniti(
            $"“{aranan}” için birden çok ürün buldum.{fazla}",
            YanitKaynagi.ProgramKayitlari,
            gosterilen.Select(s => $"{s.Ad}: {s.Kutu} kutu{(s.KritikMi ? " (kritik)" : string.Empty)}").ToList(),
            hedef: ProgramEkrani.StokVeUrunler);
    }

    private async Task<AsistanYaniti> KritikStokAsync(CancellationToken iptal)
    {
        var satirlar = await _sorgular.KritikStokAsync(iptal);
        var tukenen = await _sorgular.TukenenUrunSayisiAsync(iptal);
        if (satirlar.Count == 0)
        {
            return new AsistanYaniti(tukenen == 0 ? "Kritik seviyenin altında ürün yok." : $"Kritik seviyede ürün yok, {tukenen} ürün tükenmiş.", YanitKaynagi.ProgramKayitlari, hedef: ProgramEkrani.StokVeUrunler);
        }
        return new AsistanYaniti(
            $"Kritik seviyede {satirlar.Count} ürün var{(tukenen == 0 ? string.Empty : $", {tukenen} ürün de tükenmiş")}.{(satirlar.Count > ListeSiniri ? $" En az kalan {ListeSiniri} tanesi:" : string.Empty)}",
            YanitKaynagi.ProgramKayitlari,
            satirlar.OrderBy(s => s.Kutu).ThenBy(s => s.Ad, StringComparer.Create(Turkce, true)).Take(ListeSiniri).Select(s => $"{s.Ad}: {s.Kutu} kutu (kritik seviye {s.KritikSeviye})").ToList(),
            hedef: ProgramEkrani.StokVeUrunler);
    }

    private async Task<AsistanYaniti> MiadAsync(int gun, CancellationToken iptal)
    {
        var bugun = TurkiyeSaati.Bugun(_saat);
        var satirlar = await _sorgular.MiadiYaklasanAsync(bugun.AddDays(gun), iptal);
        if (satirlar.Count == 0)
        {
            return new AsistanYaniti($"Önümüzdeki {gun} gün içinde miadı dolan kutu yok.", YanitKaynagi.ProgramKayitlari, hedef: ProgramEkrani.StokVeUrunler);
        }
        var kutu = satirlar.Sum(s => s.Kutu);
        return new AsistanYaniti(
            $"Önümüzdeki {gun} gün içinde {satirlar.Count} partide toplam {kutu} kutunun miadı doluyor.{(satirlar.Count > ListeSiniri ? $" En yakın {ListeSiniri} tanesi:" : string.Empty)}",
            YanitKaynagi.ProgramKayitlari,
            satirlar.OrderBy(s => s.SonKullanma).Take(ListeSiniri).Select(s => $"{s.Ad}: {s.Kutu} kutu, miadı {s.SonKullanma.ToString("dd.MM.yyyy", Turkce)}").ToList(),
            hedef: ProgramEkrani.StokVeUrunler);
    }

    private async Task<AsistanYaniti> SatisAsync(int gun, CancellationToken iptal)
    {
        var (bas, bit) = Aralik(gun);
        var toplam = await _sorgular.SatisToplamiAsync(bas, bit, iptal);
        var metin = toplam.SatisSayisi == 0
            ? $"{DonemMetni(gun)} tamamlanmış satış yok."
            : $"{DonemMetni(gun)} {toplam.SatisSayisi} satış tamamlandı, toplam tutar {Para.Metin(toplam.Ciro)}.";
        return new AsistanYaniti(metin, YanitKaynagi.ProgramKayitlari, not: "Reçeteli ve perakende satışlar birlikte sayılır.", hedef: ProgramEkrani.Raporlar);
    }

    private async Task<AsistanYaniti> EnCokSatanlarAsync(int gun, CancellationToken iptal)
    {
        var (bas, bit) = Aralik(gun);
        var satirlar = await _sorgular.EnCokSatanlarAsync(bas, bit, ListeSiniri, iptal);
        if (satirlar.Count == 0)
        {
            return new AsistanYaniti($"{DonemMetni(gun)} satılan ürün yok.", YanitKaynagi.ProgramKayitlari, hedef: ProgramEkrani.Raporlar);
        }
        return new AsistanYaniti(
            $"{DonemMetni(gun)} en çok satan ürünler:",
            YanitKaynagi.ProgramKayitlari,
            satirlar.Select(s => $"{s.Ad}: {s.Adet} adet").ToList(),
            numarali: true,
            hedef: ProgramEkrani.Raporlar);
    }

    private async Task<AsistanYaniti> ReceteAsync(int gun, CancellationToken iptal)
    {
        var (bas, bit) = Aralik(gun);
        var sayilar = await _sorgular.ReceteSayilariAsync(bas, bit, iptal);
        if (sayilar.Toplam == 0)
        {
            return new AsistanYaniti($"{DonemMetni(gun)} karşılanan reçete yok.", YanitKaynagi.ProgramKayitlari, hedef: ProgramEkrani.ReceteKarsila);
        }
        return new AsistanYaniti(
            $"{DonemMetni(gun)} {sayilar.Karsilanan} reçete karşılandı.",
            YanitKaynagi.ProgramKayitlari,
            [
                $"Giden kutusunda bekleyen: {sayilar.GidenKutusunda}",
                $"Reddedilen: {sayilar.Reddedilen}"
            ],
            hedef: ProgramEkrani.ReceteKarsila);
    }

    private async Task<AsistanYaniti> GidenKutusuAsync(CancellationToken iptal)
    {
        var sayi = await _sorgular.GidenKutusundakiReceteSayisiAsync(iptal);
        return new AsistanYaniti(
            sayi == 0 ? "Giden kutusunda bekleyen reçete yok." : $"Giden kutusunda {sayi} reçete MEDULA'ya gönderilmeyi bekliyor.",
            YanitKaynagi.ProgramKayitlari,
            hedef: ProgramEkrani.ReceteKarsila);
    }

    private async Task<AsistanYaniti> HastaAsync(CancellationToken iptal)
    {
        var sayi = await _sorgular.HastaSayisiAsync(iptal);
        return new AsistanYaniti(
            sayi == 0 ? "Kayıtlı hasta yok." : $"Programda kayıtlı {sayi} aktif hasta var.",
            YanitKaynagi.ProgramKayitlari,
            hedef: ProgramEkrani.HastalarVeVeresiye);
    }

    private async Task<AsistanYaniti> VeresiyeAsync(CancellationToken iptal)
    {
        var toplam = await _sorgular.VeresiyeToplamiAsync(iptal);
        return new AsistanYaniti(
            toplam.BorcluHesap == 0
                ? "Veresiye borcu olan hasta yok."
                : $"{toplam.BorcluHesap} hastanın veresiye borcu var, toplam {Para.Metin(toplam.ToplamBorc)}.",
            YanitKaynagi.ProgramKayitlari,
            hedef: ProgramEkrani.HastalarVeVeresiye);
    }

    private async Task<AsistanYaniti> SutDegisiklikleriAsync(CancellationToken iptal)
    {
        var duyurular = await _sorgular.SutDuyurulariAsync(Aralik(SutKararGunu).Bas, iptal);
        var bekleyenler = duyurular.Where(d => d.Durum == SutDuyuruDurumu.Bekliyor).ToList();
        if (bekleyenler.Count > 0)
        {
            return SutMesaji.Bekleyenler(bekleyenler, d => _ozetler?.Getir(d) ?? SutOzeti.Hazir(d), ListeSiniri);
        }
        return SutMesaji.KararVerilenler(duyurular, SutKararGunu, ListeSiniri);
    }

    private static AsistanYaniti Bulunamadi(string? metin) =>
        new(metin ?? BulunamadiMetni, YanitKaynagi.ProgramKayitlari);
}
