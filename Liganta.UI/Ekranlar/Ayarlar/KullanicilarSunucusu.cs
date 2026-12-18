using Liganta.Core.Zaman;
using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;

namespace Liganta.UI.Ekranlar.Ayarlar;

public sealed class KullanicilarSunucusu
{
    private readonly IKullanicilarGorunumu _gorunum;
    private readonly IKullaniciYonetimServisi _servis;
    private readonly IKullaniciPencereleri _pencereler;
    private readonly TimeProvider _saat;
    private readonly SemaphoreSlim _kilit;
    private readonly Func<IWin32Window?> _sahip;
    private IReadOnlyList<KullaniciSatiri> _satirlar = [];
    private KullaniciSatiri? _secili;

    public KullanicilarSunucusu(
        IKullanicilarGorunumu gorunum,
        IKullaniciYonetimServisi servis,
        IKullaniciPencereleri pencereler,
        TimeProvider saat,
        SemaphoreSlim kilit,
        Func<IWin32Window?> sahip)
    {
        _gorunum = gorunum ?? throw new ArgumentNullException(nameof(gorunum));
        _servis = servis ?? throw new ArgumentNullException(nameof(servis));
        _pencereler = pencereler ?? throw new ArgumentNullException(nameof(pencereler));
        _saat = saat ?? throw new ArgumentNullException(nameof(saat));
        _kilit = kilit ?? throw new ArgumentNullException(nameof(kilit));
        _sahip = sahip ?? throw new ArgumentNullException(nameof(sahip));
    }

    public async Task YukleAsync(CancellationToken iptal)
    {
        await _kilit.WaitAsync(iptal);
        try
        {
            await ListeyiYukleAsync(iptal);
        }
        finally
        {
            _kilit.Release();
        }
    }

    private async Task ListeyiYukleAsync(CancellationToken iptal, Guid? seciliId = null)
    {
        var kayitlar = await _servis.ListeleAsync(true, iptal);
        var simdi = TurkiyeSaati.SimdiYerel(_saat);
        _satirlar = kayitlar.Select(k => new KullaniciSatiri(k, simdi)).ToList();
        _secili = _satirlar.FirstOrDefault(s => s.Id == seciliId) ?? _satirlar.FirstOrDefault();
        _gorunum.SatirlariGoster(_satirlar, _secili?.Id);
        SeciliGuncelle();
    }

    public void SecimDegisti(KullaniciSatiri? satir)
    {
        _secili = satir;
        SeciliGuncelle();
    }

    public async Task EkleAsync(CancellationToken iptal)
    {
        if (!_pencereler.KullaniciEkleGoster(_sahip()))
        {
            return;
        }
        await YukleAsync(iptal);
        _gorunum.BildirimGoster("Kullanıcı eklendi. Giriş ekranında kutucuğu görünür.", false);
    }

    public void ParolaSifirla()
    {
        var secili = _secili;
        if (secili is null || !_pencereler.ParolaSifirlaGoster(_sahip(), secili.Kayit))
        {
            return;
        }
        _gorunum.BildirimGoster($"{secili.Kayit.AdSoyad} için yeni parola kaydedildi. Parolayı ona kendiniz iletin.", false);
    }

    public async Task AktiflestirAsync(CancellationToken iptal)
    {
        var secili = _secili;
        if (secili is null)
        {
            return;
        }
        await IslemYapAsync(async () =>
        {
            var sonuc = await _servis.AktiflestirAsync(secili.Id, iptal);
            _gorunum.BildirimGoster(sonuc.Basarili ? sonuc.Mesaj : sonuc.Hatalar.IlkHata(string.Empty) ?? sonuc.Mesaj, !sonuc.Basarili);
        }, iptal);
    }

    public async Task SilAsync(CancellationToken iptal)
    {
        var secili = _secili;
        if (secili is null)
        {
            return;
        }
        var soru = $"{secili.Kayit.AdSoyad} silinsin mi? İşlem yapmış bir kullanıcı silinmez; pasifleştirilir ve geçmiş kayıtlarda adı kalır.";
        if (!_gorunum.OnayIste(soru, "Devam et"))
        {
            return;
        }
        await IslemYapAsync(async () =>
        {
            var sonuc = await _servis.SilAsync(secili.Id, iptal);
            _gorunum.BildirimGoster(sonuc.Mesaj, !sonuc.Basarili);
        }, iptal);
    }

    private async Task IslemYapAsync(Func<Task> islem, CancellationToken iptal)
    {
        _gorunum.MesgulGoster(true);
        try
        {
            await _kilit.WaitAsync(iptal);
            try
            {
                await islem();
                await ListeyiYukleAsync(iptal, _secili?.Id);
            }
            finally
            {
                _kilit.Release();
            }
        }
        finally
        {
            _gorunum.MesgulGoster(false);
        }
    }

    private void SeciliGuncelle()
    {
        _gorunum.YetkileriGoster(_secili);
        var kendisi = _secili?.Kayit.KendisiMi ?? false;
        _gorunum.DugmeleriAyarla(
            _secili is not null,
            _secili is { Kayit.Aktif: false },
            _secili is not null && !kendisi);
    }
}
