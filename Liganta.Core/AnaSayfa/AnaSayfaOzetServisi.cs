using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.AnaSayfa;

public sealed class AnaSayfaOzetServisi : IAnaSayfaOzetServisi
{
    public const int MiadGunu = 60;

    public const int AcilMiadGunu = 15;

    public const string ListeyiAcMetni = "Listeyi aç";

    private readonly IStokServisi _stok;
    private readonly IUrunRepository _urunler;
    private readonly TimeProvider _saat;
    private readonly IItsRepository? _its;
    private readonly IYetkiDenetleyici? _yetki;

    public AnaSayfaOzetServisi(IStokServisi stok, IUrunRepository urunler, TimeProvider saat, IItsRepository? its = null, IYetkiDenetleyici? yetki = null)
    {
        ArgumentNullException.ThrowIfNull(stok);
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(saat);
        _stok = stok;
        _urunler = urunler;
        _saat = saat;
        _its = its;
        _yetki = yetki;
    }

    private DateTime Simdi => TurkiyeSaati.SimdiYerel(_saat);

    public async Task<AnaSayfaOzeti> OzetGetirAsync(CancellationToken iptal = default)
    {
        var veri = await VeriTopla(iptal);
        var simdi = Simdi;
        return new AnaSayfaOzeti(simdi, GunSelami.Selam(simdi), GunSelami.TarihMetni(simdi), veri.Ozet, veri.Isler);
    }

    public async Task<StokOzeti> StokOzetiGetirAsync(CancellationToken iptal = default) => (await VeriTopla(iptal)).Ozet;

    public async Task<IReadOnlyList<IlgilenilecekIs>> IlgilenilecekIsleriGetirAsync(CancellationToken iptal = default) => (await VeriTopla(iptal)).Isler;

    private async Task<(StokOzeti Ozet, IReadOnlyList<IlgilenilecekIs> Isler)> VeriTopla(CancellationToken iptal)
    {
        var urunler = await _urunler.ListeleAsync(false, iptal);
        var miadiYaklasanlar = await _stok.MiadiYaklasanlarAsync(MiadGunu, iptal);
        var kritikler = (await _stok.KritikStoktakilerAsync(iptal)).Where(k => k.MevcutMiktar > 0).ToList();
        var tukenenler = await _stok.TukenenlerAsync(iptal);

        var fiyatlar = urunler.ToDictionary(u => u.Id, u => u.SatisFiyati);
        var kutuSayisi = miadiYaklasanlar.Sum(m => m.Miktar);
        var toplamDeger = miadiYaklasanlar.Sum(m => m.Miktar * (fiyatlar.TryGetValue(m.UrunId, out var fiyat) ? fiyat : 0m));

        var ozet = new StokOzeti(
            urunler.Count(u => u.Aktif),
            kritikler.Count,
            tukenenler.Count,
            kutuSayisi,
            miadiYaklasanlar.Count,
            toplamDeger,
            MiadGunu);

        var isler = new List<IlgilenilecekIs>();
        if (kutuSayisi > 0)
        {
            isler.Add(MiadIsi(miadiYaklasanlar, kutuSayisi, toplamDeger));
        }
        if (kritikler.Count > 0)
        {
            isler.Add(KritikStokIsi(kritikler));
        }
        if (tukenenler.Count > 0)
        {
            isler.Add(TukenenStokIsi(tukenenler));
        }
        if (_its is not null && (_yetki is null || _yetki.YetkisiVarMi(Yetki.MalKabul))
            && await _its.SonKarsilastirmaAsync(iptal) is { FarkSayisi: > 0 } karsilastirma)
        {
            isler.Add(new IlgilenilecekIs(
                IlgilenilecekIsTuru.ItsFarki,
                IsOnemi.Orta,
                karsilastirma.FarkSayisi,
                $"{karsilastirma.FarkSayisi} kutu İTS ile tutmuyor",
                "Satış tuşuna basılmamış ya da mal kabulde okutulmamış kutular olabilir. Tek tek bakıp düzeltebilirsiniz.",
                ListeyiAcMetni));
        }

        return (ozet, isler.OrderBy(i => i.Onem).ThenBy(i => i.Tur).ToList());
    }

    private static IlgilenilecekIs MiadIsi(IReadOnlyList<MiadiYaklasanParti> partiler, int kutuSayisi, decimal toplamDeger)
    {
        var enYakin = partiler.MinBy(p => p.KalanGun)!;
        var kalanMetni = enYakin.KalanGun <= 0
            ? "miadı bugün doluyor"
            : $"miadına {enYakin.KalanGun} gün kaldı";
        var onem = enYakin.KalanGun <= AcilMiadGunu ? IsOnemi.Yuksek : IsOnemi.Orta;
        return new IlgilenilecekIs(
            IlgilenilecekIsTuru.MiadiYaklasan,
            onem,
            kutuSayisi,
            $"{kutuSayisi} kutunun miadı {MiadGunu} gün içinde doluyor",
            $"Toplam satış değeri {Para.Metin(toplamDeger)}. En yakını {enYakin.UrunAdi}, {kalanMetni}. Satışta önce bu kutular düşülür.",
            ListeyiAcMetni);
    }

    private static IlgilenilecekIs KritikStokIsi(IReadOnlyList<KritikStokBilgisi> kritikler)
    {
        var enEksik = kritikler.MaxBy(k => k.Eksik)!;
        return new IlgilenilecekIs(
            IlgilenilecekIsTuru.KritikStok,
            IsOnemi.Orta,
            kritikler.Count,
            $"{kritikler.Count} ürün kritik stok seviyesinin altında",
            $"En çok eksik olan {enEksik.UrunAdi}: {enEksik.MevcutMiktar} kutu var, en az {enEksik.KritikStokSeviyesi} olmalı. Sipariş verirken bu listeye bakın.",
            ListeyiAcMetni);
    }

    private static IlgilenilecekIs TukenenStokIsi(IReadOnlyList<KritikStokBilgisi> tukenenler)
    {
        var enEksik = tukenenler.MaxBy(k => k.KritikStokSeviyesi)!;
        return new IlgilenilecekIs(
            IlgilenilecekIsTuru.TukenenStok,
            IsOnemi.Yuksek,
            tukenenler.Count,
            $"{tukenenler.Count} ürün tükendi",
            $"Rafta hiç kalmadı, isteyen hastaya verilemez. İlk sipariş verilecek ürün {enEksik.UrunAdi}.",
            ListeyiAcMetni);
    }
}
