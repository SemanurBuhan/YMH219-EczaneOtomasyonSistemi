using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Kalicilik;
using Liganta.Core.Kimlik;
using Liganta.Core.Zaman;

namespace Liganta.Core.Hastalar;

public sealed class HastaServisi : IHastaServisi
{
    private readonly IHastaRepository _hastalar;
    private readonly IYetkiDenetleyici _yetki;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;

    public HastaServisi(IHastaRepository hastalar, IYetkiDenetleyici yetki, TimeProvider saat, IDenetimKaydedici denetim)
    {
        ArgumentNullException.ThrowIfNull(hastalar);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _hastalar = hastalar;
        _yetki = yetki;
        _saat = saat;
        _denetim = denetim;
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    public async Task<Hasta> EkleAsync(HastaGirdisi girdi, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Hastalar);
        ArgumentNullException.ThrowIfNull(girdi);
        var (tc, telefon) = Cozumle(girdi);
        await TcCakismasiniDenetleAsync(tc, null, iptal);
        var hasta = new Hasta(girdi.AdSoyad ?? string.Empty, tc, telefon, girdi.DogumTarihi, Simdi);
        await _hastalar.EkleAsync(hasta, iptal);
        await TcCakismasiylaKaydetAsync(tc, iptal);
        await _denetim.KaydetAsync(DenetimIslemi.HastaEklendi, $"{hasta.KisaAd} hasta olarak eklendi.", iptal);
        return hasta;
    }

    public async Task<Hasta> GuncelleAsync(Guid hastaId, HastaGirdisi girdi, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Hastalar);
        ArgumentNullException.ThrowIfNull(girdi);
        var hasta = await HastaBulAsync(hastaId, iptal);
        var (tc, telefon) = Cozumle(girdi);
        await TcCakismasiniDenetleAsync(tc, hastaId, iptal);
        hasta.BilgileriGuncelle(girdi.AdSoyad ?? string.Empty, tc, telefon, girdi.DogumTarihi, TurkiyeSaati.Gun(Simdi));
        await _hastalar.GuncelleAsync(hasta, iptal);
        await TcCakismasiylaKaydetAsync(tc, iptal);
        await _denetim.KaydetAsync(DenetimIslemi.HastaGuncellendi, $"{hasta.KisaAd} bilgileri güncellendi.", iptal);
        return hasta;
    }

    public async Task<Hasta> GetirAsync(Guid hastaId, CancellationToken iptal = default)
    {
        OkumaYetkisiGerektir();
        return await HastaBulAsync(hastaId, iptal);
    }

    public async Task<IReadOnlyList<Hasta>> ListeGetirAsync(string? arama, int enFazla = 200, CancellationToken iptal = default)
    {
        OkumaYetkisiGerektir();
        return string.IsNullOrWhiteSpace(arama)
            ? await _hastalar.TumunuGetirAsync(enFazla, iptal)
            : await _hastalar.AraAsync(arama, enFazla, iptal);
    }

    public Task<int> KayitSayisiAsync(CancellationToken iptal = default)
    {
        OkumaYetkisiGerektir();
        return _hastalar.SayAsync(iptal);
    }

    public async Task PasiflestirAsync(Guid hastaId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Hastalar);
        var hasta = await HastaBulAsync(hastaId, iptal);
        hasta.Pasiflestir();
        await _hastalar.GuncelleAsync(hasta, iptal);
        await _hastalar.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.HastaPasiflestirildi, $"{hasta.KisaAd} pasifleştirildi.", iptal);
    }

    public async Task AktiflestirAsync(Guid hastaId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Hastalar);
        var hasta = await HastaBulAsync(hastaId, iptal);
        hasta.Aktiflestir();
        await _hastalar.GuncelleAsync(hasta, iptal);
        await _hastalar.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.HastaAktiflestirildi, $"{hasta.KisaAd} yeniden aktifleştirildi.", iptal);
    }

    public async Task<Hasta> SmsIzniAyarlaAsync(Guid hastaId, bool izin, string? rizaSekli = null, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Hastalar);
        var hasta = await HastaBulAsync(hastaId, iptal);
        if (izin)
        {
            hasta.KvkkRizasiAl(Simdi, rizaSekli ?? Hasta.VarsayilanRizaSekli);
        }
        hasta.SmsIzniDegistir(izin);
        await _hastalar.GuncelleAsync(hasta, iptal);
        await _hastalar.KaydetAsync(iptal);
        await _denetim.KaydetAsync(DenetimIslemi.SmsIzniDegistirildi, $"{hasta.KisaAd} için SMS izni {(izin ? "açıldı" : "kapatıldı")}.", iptal);
        return hasta;
    }

    private void OkumaYetkisiGerektir()
    {
        if (!_yetki.YetkisiVarMi(Yetki.CariVeVeresiye))
        {
            _yetki.Gerektir(Yetki.Hastalar);
        }
    }

    private async Task<Hasta> HastaBulAsync(Guid hastaId, CancellationToken iptal) =>
        await _hastalar.GetirAsync(hastaId, iptal) ?? throw new HastaHatasi("Hasta bulunamadı. Listeyi yenileyip tekrar deneyin.");

    private static (TcKimlikNo? Tc, TelefonNumarasi? Telefon) Cozumle(HastaGirdisi girdi)
    {
        TcKimlikNo? tc = string.IsNullOrWhiteSpace(girdi.TcKimlikNo) ? null : TcKimlikNo.Olustur(girdi.TcKimlikNo);
        TelefonNumarasi? telefon = string.IsNullOrWhiteSpace(girdi.Telefon) ? null : TelefonNumarasi.Olustur(girdi.Telefon);
        return (tc, telefon);
    }

    private async Task TcCakismasiniDenetleAsync(TcKimlikNo? tc, Guid? kendiId, CancellationToken iptal)
    {
        if (tc is null)
        {
            return;
        }
        if (await _hastalar.TcIleBulAsync(tc, iptal) is { } mevcut && mevcut.Id != kendiId)
        {
            throw new HastaHatasi($"Bu TC kimlik numarası {mevcut.KisaAd} adına kayıtlı. Aynı hasta ise onun kaydını açın.");
        }
    }

    private async Task TcCakismasiylaKaydetAsync(TcKimlikNo? tc, CancellationToken iptal)
    {
        try
        {
            await _hastalar.KaydetAsync(iptal);
        }
        catch (BenzersizlikHatasi) when (tc is not null)
        {
            throw new HastaHatasi("Bu TC kimlik numarası başka bir hastaya kayıtlı. Aynı hasta ise onun kaydını açın.");
        }
    }
}
