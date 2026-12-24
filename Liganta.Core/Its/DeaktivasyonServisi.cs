using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Isler;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Stok;
using Liganta.Core.Zaman;

namespace Liganta.Core.Its;

public sealed class DeaktivasyonServisi : IDeaktivasyonServisi
{
    private readonly IKarekodListeRepository _depo;
    private readonly IStokRepository _stok;
    private readonly IKarekodKutuRepository _kutular;
    private readonly IUrunRepository _urunler;
    private readonly IKarekodCozucu _cozucu;
    private readonly IItsBildirimKuyrugu _kuyruk;
    private readonly ISiraliIslem _sira;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IOturum _oturum;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;

    public DeaktivasyonServisi(
        IKarekodListeRepository depo,
        IStokRepository stok,
        IKarekodKutuRepository kutular,
        IUrunRepository urunler,
        IKarekodCozucu cozucu,
        IItsBildirimKuyrugu kuyruk,
        ISiraliIslem sira,
        IYetkiDenetleyici yetki,
        IOturum oturum,
        TimeProvider saat,
        IDenetimKaydedici denetim)
    {
        ArgumentNullException.ThrowIfNull(depo);
        ArgumentNullException.ThrowIfNull(stok);
        ArgumentNullException.ThrowIfNull(kutular);
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(cozucu);
        ArgumentNullException.ThrowIfNull(kuyruk);
        ArgumentNullException.ThrowIfNull(sira);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _depo = depo;
        _stok = stok;
        _kutular = kutular;
        _urunler = urunler;
        _cozucu = cozucu;
        _kuyruk = kuyruk;
        _sira = sira;
        _yetki = yetki;
        _oturum = oturum;
        _saat = saat;
        _denetim = denetim;
    }

    public async Task<DeaktivasyonAdayi> KutuBulAsync(string karekodYaDaSeriNo, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.MalKabul);
        if (string.IsNullOrWhiteSpace(karekodYaDaSeriNo))
        {
            throw new ItsHatasi("Kutunun karekodunu okutun ya da seri numarasını yazın.");
        }
        IReadOnlyList<KarekodKutu> kutular = _cozucu.TryCoz(karekodYaDaSeriNo, out var bilgi)
            ? await _stok.KutuBulAsync(bilgi.Gtin, bilgi.SeriNo, iptal) is { } bulunan ? [bulunan] : []
            : await _depo.SeriNoIleBulAsync(karekodYaDaSeriNo.Trim(), iptal);
        var kutu = kutular.Count switch
        {
            0 => throw new ItsHatasi("Bu kutu programda kayıtlı değil. Seri numarasını kontrol edin."),
            1 => kutular[0],
            _ => throw new ItsHatasi("Bu seri numarası birden çok üründe var. Kutunun karekodunu okutun.")
        };
        StoktaOlmali(kutu);
        var parti = await PartiGetirAsync(kutu, iptal);
        var adlar = await _urunler.AdlariGetirAsync([parti.UrunId], iptal);
        return new DeaktivasyonAdayi(kutu.Id, parti.UrunId, adlar.GetValueOrDefault(parti.UrunId, StokServisi.SilinmisUrunAdi), kutu.SeriNo, kutu.PartiNo, kutu.SonKullanmaTarihi, Deaktivasyon.SecilebilirNedenler(kutu.SonKullanmaTarihi, TurkiyeSaati.Bugun(_saat)));
    }

    public async Task DeaktiveEtAsync(Guid kutuId, DeaktivasyonNedeni neden, string? aciklama, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.MalKabul);
        var kullaniciId = _oturum.KullaniciId ?? throw new YetkisizIslemHatasi(Yetki.MalKabul, false);
        var temizAciklama = Deaktivasyon.AciklamaDogrula(neden, aciklama);
        var ilk = await _kutular.KutuGetirAsync(kutuId, iptal) ?? throw new ItsHatasi("Kutu bulunamadı.");
        if (!Deaktivasyon.SecilebilirNedenler(ilk.SonKullanmaTarihi, TurkiyeSaati.Bugun(_saat)).Contains(neden))
        {
            throw new ItsHatasi($"Bu kutunun miadı {ilk.SonKullanmaTarihi:dd.MM.yyyy} tarihinde dolacak; \"{Deaktivasyon.NedenAdi(neden)}\" seçilemez. Başka bir neden seçin.");
        }
        var urunId = (await PartiGetirAsync(ilk, iptal)).UrunId;
        var seriNo = await _sira.SiraylaAsync(SiraAnahtarlari.UrunStoklari([urunId]), async t =>
        {
            var simdi = TurkiyeSaati.SimdiUtc(_saat);
            if (!await _kutular.AyirAsync(kutuId, simdi, t))
            {
                StoktaOlmali(await _kutular.KutuGetirAsync(kutuId, t) ?? ilk);
                throw new ItsHatasi("Kutunun durumu siz bakarken değişti. Yeniden okutun.");
            }
            var kutu = await _kutular.KutuGetirAsync(kutuId, t) ?? throw new ItsHatasi("Kutu bulunamadı.");
            var parti = await PartiGetirAsync(kutu, t);
            kutu.AyirmayiBirak(simdi);
            kutu.ImhaEt(simdi);
            parti.Dus(1);
            await _stok.KutuGuncelleAsync(kutu, t);
            await _stok.PartiGuncelleAsync(parti, t);
            await _stok.HareketEkleAsync(new StokHareketi(urunId, parti.Id, StokHareketTuru.Imha, 1, simdi, $"Deaktivasyon, seri no {kutu.SeriNo}: {Deaktivasyon.NedenAdi(neden)}"), t);
            await _depo.DeaktivasyonEkleAsync(new Deaktivasyon(kutu, neden, temizAciklama, simdi, kullaniciId), t);
            await _kuyruk.EkleAsync(kutu, ItsBildirimTuru.Deaktivasyon, t);
            await _stok.KaydetAsync(t);
            return kutu.SeriNo;
        }, iptal);
        await _denetim.KaydetAsync(DenetimIslemi.KutuDeaktiveEdildi, $"Seri no {seriNo}: {Deaktivasyon.NedenAdi(neden)}.", iptal);
    }

    public Task<IReadOnlyList<DeaktivasyonSatiri>> ListeleAsync(CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.MalKabul);
        return _depo.DeaktivasyonlariGetirAsync(iptal);
    }

    private async Task<StokPartisi> PartiGetirAsync(KarekodKutu kutu, CancellationToken iptal) =>
        await _stok.PartiGetirAsync(kutu.StokPartisiId, iptal) ?? throw new ItsHatasi("Kutunun partisi bulunamadı.");

    private static void StoktaOlmali(KarekodKutu kutu)
    {
        if (!kutu.StoktaMi)
        {
            throw new ItsHatasi(kutu.Durum switch
            {
                KarekodKutuDurumu.Satildi => "Bu kutu satılmış, deaktive edilemez.",
                KarekodKutuDurumu.Ayrildi => "Bu kutu açık bir satışın sepetinde. Önce satıştan çıkarın.",
                KarekodKutuDurumu.ImhaEdildi => "Bu kutu zaten deaktive edilmiş.",
                _ => "Bu kutu stokta değil, deaktive edilemez."
            });
        }
    }
}
