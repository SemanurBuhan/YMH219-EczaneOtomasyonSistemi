using System.Globalization;
using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Isler;
using Liganta.Core.Kimlik;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.StokDosyasi;

public sealed class StokDosyasiServisi : IStokDosyasiServisi
{
    public const string DegistiMesaji = "Dosya kontrol edildikten sonra stok kayıtları değişmiş. Hiçbir şey yüklenmedi; dosyayı yeniden seçip kontrol edin.";

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly IReadOnlyList<ITabloBicimi> Bicimler = [new ExcelTabloBicimi(), new CsvTabloBicimi()];

    private readonly IStokDosyasiRepository _depo;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IDenetimKaydedici _denetim;
    private readonly ISiraliIslem _sira;
    private readonly TimeProvider _saat;
    private readonly StokDosyasiCozucu _cozucu = new();

    public StokDosyasiServisi(IStokDosyasiRepository depo, IYetkiDenetleyici yetki, IDenetimKaydedici denetim, ISiraliIslem sira, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(depo);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(denetim);
        ArgumentNullException.ThrowIfNull(sira);
        ArgumentNullException.ThrowIfNull(saat);
        _depo = depo;
        _yetki = yetki;
        _denetim = denetim;
        _sira = sira;
        _saat = saat;
    }

    public static ITabloBicimi BicimBul(string dosyaAdi)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dosyaAdi);
        var uzanti = Path.GetExtension(dosyaAdi);
        return Bicimler.FirstOrDefault(b => b.Uzanti.Equals(uzanti, StringComparison.OrdinalIgnoreCase))
            ?? throw new StokDosyasiOkunamadiHatasi("Yalnızca Excel (.xlsx) ve CSV (.csv) dosyası yüklenir. Eski .xls dosyasını Excel'de .xlsx olarak kaydedin.");
    }

    public async Task<StokDosyasiOnizleme> KontrolEtAsync(Stream dosya, string dosyaAdi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(dosya);
        _yetki.Gerektir(Yetki.StokYukleme);
        var bicim = BicimBul(dosyaAdi);
        if (dosya.CanSeek && dosya.Length > StokDosyasiSinirlari.EnFazlaBayt)
        {
            throw new StokDosyasiOkunamadiHatasi("Dosya 20 MB'tan büyük. Dosyayı bölüp parça parça yükleyin.");
        }
        var tablo = await Task.Run(() => bicim.Oku(dosya), iptal);
        return await OnizleAsync(Path.GetFileName(dosyaAdi), tablo, iptal);
    }

    public async Task<StokDosyasiSonucu> YukleAsync(StokDosyasiOnizleme onizleme, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(onizleme);
        _yetki.Gerektir(Yetki.StokYukleme);
        if (!onizleme.YuklenebilirMi)
        {
            throw new InvalidOperationException("Hatalı ya da yeni kayıt içermeyen dosya yüklenemez.");
        }
        return await _sira.SiraylaAsync(SiraAnahtarlari.UrunKartlari, t => YukleIcAsync(onizleme, t), iptal);
    }

    public void SablonYaz(Stream hedef, string dosyaAdi)
    {
        ArgumentNullException.ThrowIfNull(hedef);
        BicimBul(dosyaAdi).Yaz(hedef, [StokDosyasiSutunlari.Hepsi]);
    }

    private async Task<StokDosyasiOnizleme> OnizleAsync(string dosyaAdi, IReadOnlyList<TabloSatiri> tablo, CancellationToken iptal)
    {
        var (satirlar, okumaHatalari) = _cozucu.Coz(tablo, TurkiyeSaati.Bugun(_saat));
        var mevcut = await _depo.MevcutlariGetirAsync(iptal);
        var hatalar = new List<StokDosyasiHatasi>(okumaHatalari);
        var sonuc = new List<StokDosyasiOnizlemeSatiri>(satirlar.Count);
        foreach (var satir in satirlar)
        {
            var gtin = satir.Barkod.Gtin14;
            var urun = mevcut.Urunler.GetValueOrDefault(gtin);
            if (urun is not null && urun.IlacMi != satir.IlacMi)
            {
                hatalar.Add(new StokDosyasiHatasi(satir.SatirNo, StokDosyasiSutunlari.Tur, $"Bu barkod programda {(urun.IlacMi ? "ilaç" : "ilaç dışı ürün")} olarak kayıtlı: {urun.Ad}"));
                continue;
            }
            if (satir.Miktar == 0)
            {
                sonuc.Add(new StokDosyasiOnizlemeSatiri(satir, urun is null ? StokSatiriDurumu.YalnizcaKart : StokSatiriDurumu.ZatenKayitli, urun?.Id));
                continue;
            }
            if (urun is not null && mevcut.Partiler.Contains((urun.Id, satir.PartiNo!, satir.SonKullanmaTarihi!.Value)))
            {
                sonuc.Add(new StokDosyasiOnizlemeSatiri(satir, StokSatiriDurumu.ZatenKayitli, urun.Id));
                continue;
            }
            if (satir.SeriNumaralari.FirstOrDefault(s => mevcut.Kutular.Contains((gtin, s))) is { } kayitli)
            {
                hatalar.Add(new StokDosyasiHatasi(satir.SatirNo, StokDosyasiSutunlari.SeriNumaralari, $"{kayitli} seri numaralı kutu başka bir partide kayıtlı."));
                continue;
            }
            sonuc.Add(new StokDosyasiOnizlemeSatiri(satir, urun is null ? StokSatiriDurumu.YeniUrun : StokSatiriDurumu.YeniStok, urun?.Id));
        }
        return new StokDosyasiOnizleme(dosyaAdi, tablo, sonuc, hatalar.OrderBy(h => h.SatirNo).ToList());
    }

    private async Task<StokDosyasiSonucu> YukleIcAsync(StokDosyasiOnizleme onaylanan, CancellationToken iptal)
    {
        var guncel = await OnizleAsync(onaylanan.DosyaAdi, onaylanan.Tablo, iptal);
        if (!guncel.YuklenebilirMi || guncel.YeniUrunSayisi != onaylanan.YeniUrunSayisi || guncel.KutuSayisi != onaylanan.KutuSayisi)
        {
            throw new StokDosyasiOkunamadiHatasi(DegistiMesaji);
        }

        var simdi = TurkiyeSaati.SimdiUtc(_saat);
        var kayitlar = KayitlariHazirla(guncel, simdi);
        await _depo.KaydetAsync(kayitlar, iptal);
        var sonuc = new StokDosyasiSonucu(kayitlar.Urunler.Count, kayitlar.Partiler.Count, guncel.KutuSayisi, guncel.ZatenKayitliSayisi);
        await _denetim.KaydetAsync(
            DenetimIslemi.StokDosyasiYuklendi,
            $"{DenetimKaydi.Kisalt(guncel.DosyaAdi, 100)}: {sonuc.UrunSayisi.ToString("N0", Turkce)} yeni ürün, {sonuc.PartiSayisi.ToString("N0", Turkce)} parti, {sonuc.KutuSayisi.ToString("N0", Turkce)} kutu; {sonuc.AtlananSatirSayisi.ToString("N0", Turkce)} satır zaten kayıtlıydı.",
            iptal);
        return sonuc;
    }

    private static StokDosyasiKayitlari KayitlariHazirla(StokDosyasiOnizleme onizleme, DateTime simdi)
    {
        var urunler = new Dictionary<string, Urun>();
        var partiler = new List<StokPartisi>();
        var kutular = new List<KarekodKutu>();
        var hareketler = new List<StokHareketi>();
        var aciklama = $"Stok dosyası: {DenetimKaydi.Kisalt(onizleme.DosyaAdi, 100)}";
        foreach (var (satir, durum, kayitliId) in onizleme.Satirlar)
        {
            if (durum == StokSatiriDurumu.ZatenKayitli)
            {
                continue;
            }
            var urunId = kayitliId ?? Guid.Empty;
            if (kayitliId is null)
            {
                if (!urunler.TryGetValue(satir.Barkod.Gtin14, out var urun))
                {
                    urun = satir.UrunOlustur();
                    urunler.Add(satir.Barkod.Gtin14, urun);
                }
                urunId = urun.Id;
            }
            if (satir.Miktar == 0)
            {
                continue;
            }
            var parti = new StokPartisi(urunId, satir.PartiNo!, satir.SonKullanmaTarihi!.Value, satir.Miktar, satir.AlisFiyati, simdi);
            partiler.Add(parti);
            hareketler.Add(new StokHareketi(urunId, parti.Id, StokHareketTuru.MalKabul, satir.Miktar, simdi, aciklama));
            var gtin = new Barkod(satir.Barkod.Gtin14);
            kutular.AddRange(satir.SeriNumaralari.Select(s => new KarekodKutu(gtin, s, parti.PartiNo, parti.SonKullanmaTarihi, parti.Id)));
        }
        return new StokDosyasiKayitlari([.. urunler.Values], partiler, kutular, hareketler);
    }
}
