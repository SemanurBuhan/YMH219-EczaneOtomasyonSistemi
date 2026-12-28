using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.Core.Zaman;

namespace Liganta.Core.Sut.Takip;

public sealed class SutTakipServisi : ISutTakipServisi
{
    public const int SonKararSayisi = 8;

    private readonly ISutDuyuruKaynagi _kaynak;
    private readonly ISutTakipRepository _depo;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IOturum _oturum;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;
    private readonly SutTaramaKilidi _kilit;
    private readonly SutDuyuruHabercisi? _haberci;

    public SutTakipServisi(ISutDuyuruKaynagi kaynak, ISutTakipRepository depo, IYetkiDenetleyici yetki, IOturum oturum, TimeProvider saat, IDenetimKaydedici denetim, SutTaramaKilidi? kilit = null, SutDuyuruHabercisi? haberci = null)
    {
        ArgumentNullException.ThrowIfNull(kaynak);
        ArgumentNullException.ThrowIfNull(depo);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _kaynak = kaynak;
        _depo = depo;
        _yetki = yetki;
        _oturum = oturum;
        _saat = saat;
        _denetim = denetim;
        _kilit = kilit ?? new SutTaramaKilidi();
        _haberci = haberci;
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    private DateOnly Bugun => TurkiyeSaati.Bugun(_saat);

    public Task<SutTaramaSonucu> TaraAsync(CancellationToken iptal = default) => TaraAsync(false, iptal);

    public Task<SutTaramaSonucu> SimdiTaraAsync(CancellationToken iptal = default) => TaraAsync(true, iptal);

    private async Task<SutTaramaSonucu> TaraAsync(bool siradakiniGetir, CancellationToken iptal)
    {
        _yetki.Gerektir(Yetki.SutTakibi);
        var simdi = Simdi;
        var yeni = 0;
        await _kilit.AlAsync(iptal);
        try
        {
            yeni = await YenileriEkleAsync(await _kaynak.DuyurulariGetirAsync(Bugun, iptal), int.MaxValue, simdi, iptal);
            if (yeni == 0 && siradakiniGetir)
            {
                yeni = await YenileriEkleAsync(await _kaynak.SiradakileriGetirAsync(Bugun, iptal), 1, simdi, iptal);
            }
            if (yeni > 0)
            {
                await _depo.KaydetAsync(iptal);
            }
        }
        finally
        {
            _kilit.Birak();
        }
        if (yeni > 0)
        {
            _haberci?.Bildir();
        }
        return new SutTaramaSonucu(yeni, simdi, _kaynak.OrnekMi);
    }

    private async Task<int> YenileriEkleAsync(IReadOnlyList<SutDuyuruTaslagi> taslaklar, int enFazla, DateTime simdi, CancellationToken iptal)
    {
        var yeni = 0;
        foreach (var taslak in taslaklar)
        {
            if (yeni == enFazla)
            {
                break;
            }
            if (await _depo.KaynakNoVarMiAsync(taslak.KaynakNo, iptal))
            {
                continue;
            }
            var kural = taslak.Kural.Olustur(taslak.YururlukTarihi);
            var onceki = taslak.DegistirdigiKuralKodu is { } kod ? await _depo.SonKuraliGetirAsync(kod, iptal) : null;
            if (onceki is not null && onceki.GecerlilikBaslangic >= kural.GecerlilikBaslangic)
            {
                onceki = null;
            }
            await _depo.EkleAsync(new SutDuyurusu(taslak, kural.Id, onceki?.Id, simdi), kural, iptal);
            yeni++;
        }
        return yeni;
    }

    public async Task<SutTakipOzeti> OzetGetirAsync(CancellationToken iptal = default)
    {
        HerhangiGerektir();
        var bugun = Bugun;
        var kurallar = await _depo.KurallariGetirAsync(iptal);
        var gecerli = kurallar.Where(k => k.TarihteGecerliMi(bugun)).ToList();
        var buAy = new DateOnly(bugun.Year, bugun.Month, 1);
        var buAyDegisen = kurallar.Count(k => k.OnaylayanKullaniciId is not null && k.OnayZamani is { } onay && TurkiyeSaati.Gun(onay) >= buAy);
        var riskli = gecerli.Where(k => k.RiskliGrup is not null).Select(k => k.RiskliGrup).Distinct().Count();
        var bekleyenler = await _depo.BekleyenleriGetirAsync(iptal);
        var kararlar = await _depo.SonKararlariGetirAsync(SonKararSayisi, iptal);
        return new SutTakipOzeti(gecerli.Count, buAyDegisen, riskli, bekleyenler, kararlar, bugun);
    }

    public async Task<IReadOnlyList<SutKurali>> KurallariGetirAsync(CancellationToken iptal = default)
    {
        HerhangiGerektir();
        return (await _depo.KurallariGetirAsync(iptal))
            .OrderBy(k => k.Kod, StringComparer.Ordinal)
            .ThenBy(k => k.GecerlilikBaslangic)
            .ToList();
    }

    public async Task OnaylaAsync(Guid duyuruId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.SutTakibi);
        var kullaniciId = KullaniciIdGerektir();
        var duyuru = await DuyuruGerektirAsync(duyuruId, iptal);
        var kural = await _depo.KuralGetirAsync(duyuru.KuralId, iptal)
            ?? throw new SutHatasi("Bu değişikliğin kural taslağı bulunamadı. Ekranı yenileyip yeniden deneyin.");
        var simdi = Simdi;
        duyuru.Onayla(simdi, kullaniciId);
        kural.Onayla(simdi, kullaniciId);
        if (duyuru.OncekiKuralId is { } oncekiId && await _depo.KuralGetirAsync(oncekiId, iptal) is { } onceki)
        {
            var bitis = kural.GecerlilikBaslangic.AddDays(-1);
            if (bitis >= onceki.GecerlilikBaslangic && (onceki.GecerlilikBitis is not { } mevcut || mevcut > bitis))
            {
                onceki.Sonlandir(bitis);
            }
        }
        await _depo.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.SutDegisikligiOnaylandi,
            $"SUT değişikliği onaylandı: {duyuru.Baslik} ({duyuru.KaynakAdi}, {duyuru.KaynakNo}). Kural {kural.Kod}, {SutKuralMetni.Tarih(kural.GecerlilikBaslangic)} tarihinden itibaren.", iptal);
        _haberci?.Bildir();
    }

    public async Task KuralHataliBildirAsync(Guid duyuruId, string not, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.SutTakibi);
        var kullaniciId = KullaniciIdGerektir();
        var duyuru = await DuyuruGerektirAsync(duyuruId, iptal);
        duyuru.KuralHataliBildir(Simdi, kullaniciId, not);
        await _depo.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.SutKuraliHataliBulundu,
            $"Programın hazırladığı kural hatalı bulundu: {duyuru.Baslik} ({duyuru.KaynakNo}). SUT değişikliği yürürlükte; kural düzeltilene kadar elle kontrol edilir. Not: {duyuru.HataNotu}", iptal);
        _haberci?.Bildir();
    }

    public async Task YenidenIncelemeyeAlAsync(Guid duyuruId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.SutTakibi);
        KullaniciIdGerektir();
        var duyuru = await DuyuruGerektirAsync(duyuruId, iptal);
        duyuru.YenidenIncelemeyeAl();
        await _depo.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.SutKuraliYenidenIncelemeyeAlindi,
            $"Hatalı bulunan kural yeniden onay bekleyenlere alındı: {duyuru.Baslik} ({duyuru.KaynakNo}).", iptal);
        _haberci?.Bildir();
    }

    private async Task<SutDuyurusu> DuyuruGerektirAsync(Guid id, CancellationToken iptal) =>
        await _depo.DuyuruGetirAsync(id, iptal)
        ?? throw new SutHatasi("Bu değişiklik bulunamadı. Ekranı yenileyip yeniden deneyin.");

    private void HerhangiGerektir()
    {
        if (!_yetki.YetkisiVarMi(Yetki.SutTakibi) && !_yetki.YetkisiVarMi(Yetki.KesintiTakibi))
        {
            _yetki.Gerektir(Yetki.SutTakibi);
        }
    }

    private Guid KullaniciIdGerektir() => _oturum.KullaniciId ?? throw new YetkisizIslemHatasi(Yetki.SutTakibi, false);
}
