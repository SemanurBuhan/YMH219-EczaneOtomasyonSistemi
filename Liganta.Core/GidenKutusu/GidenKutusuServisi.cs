using System.Text.Json;
using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler;
using Liganta.Core.Kalicilik;
using Liganta.Core.Receteler;
using Liganta.Core.Zaman;

namespace Liganta.Core.GidenKutusu;

public sealed class GidenKutusuServisi : IGidenKutusuServisi
{
    public const int TurBasinaEnFazla = 50;

    public static JsonSerializerOptions JsonAyarlari { get; } = new(JsonSerializerDefaults.Web);

    private readonly IGidenKutusuRepository _giden;
    private readonly IReceteRepository _receteler;
    private readonly IMedulaServisi _medula;
    private readonly TimeProvider _saat;
    private readonly GidenKutusuKilidi _kilit;

    public GidenKutusuServisi(IGidenKutusuRepository giden, IReceteRepository receteler, IMedulaServisi medula, TimeProvider saat, GidenKutusuKilidi? kilit = null)
    {
        ArgumentNullException.ThrowIfNull(giden);
        ArgumentNullException.ThrowIfNull(receteler);
        ArgumentNullException.ThrowIfNull(medula);
        ArgumentNullException.ThrowIfNull(saat);
        _giden = giden;
        _receteler = receteler;
        _medula = medula;
        _saat = saat;
        _kilit = kilit ?? new GidenKutusuKilidi();
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    public static string IcerikYaz(MedulaReceteIstegi istek) => JsonSerializer.Serialize(istek, JsonAyarlari);

    public static MedulaReceteIstegi? IcerikOku(string icerik)
    {
        try
        {
            return JsonSerializer.Deserialize<MedulaReceteIstegi>(icerik, JsonAyarlari);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public Task<int> BekleyenSayisiAsync(CancellationToken iptal = default) => _giden.BekleyenSayisiAsync(iptal);

    public async Task<GidenKutusuGonderimSonucu> BekleyenleriGonderAsync(bool zamaniBeklemeden = false, CancellationToken iptal = default)
    {
        if (!await _kilit.AlmayiDeneAsync(iptal))
        {
            return new GidenKutusuGonderimSonucu(0, 0, await _giden.BekleyenSayisiAsync(iptal), null, true);
        }
        try
        {
            return await GonderAsync(zamaniBeklemeden, iptal);
        }
        finally
        {
            _kilit.Birak();
        }
    }

    private async Task<GidenKutusuGonderimSonucu> GonderAsync(bool zamaniBeklemeden, CancellationToken iptal)
    {
        var gonderilen = 0;
        var reddedilen = 0;
        string? baglantiHatasi = null;
        var bekleyenler = await _giden.BekleyenleriGetirAsync(TurBasinaEnFazla, iptal);
        foreach (var mesaj in bekleyenler)
        {
            if (!zamaniBeklemeden && !mesaj.GonderilebilirMi(Simdi))
            {
                break;
            }
            var istek = IcerikOku(mesaj.Icerik);
            var recete = await _receteler.GetirAsync(mesaj.IlgiliKayitId, iptal);
            if (istek is null || recete is null)
            {
                mesaj.Reddedildi("Giden kutusundaki kayıt okunamadı; reçeteyi yeniden girin.", Simdi);
                if (recete is { Durum: ReceteDurumu.GidenKutusunda })
                {
                    recete.Reddet("Giden kutusundaki kayıt okunamadı; reçeteyi yeniden girin.", Simdi);
                    await _receteler.GuncelleAsync(recete, iptal);
                }
                reddedilen++;
                await KaydetAsync(mesaj, iptal);
                continue;
            }

            var sonuc = await _medula.ReceteKaydetAsync(istek, iptal);
            if (sonuc.Tur == MedulaSonucTuru.IptalEdildi)
            {
                break;
            }
            if (sonuc.OnaylandiMi && sonuc.ProvizyonNo is { } provizyon)
            {
                mesaj.Gonderildi(provizyon, Simdi);
                if (recete.Durum == ReceteDurumu.GidenKutusunda)
                {
                    recete.ProvizyonAl(provizyon, Simdi);
                }
                gonderilen++;
            }
            else if (sonuc.Tur == MedulaSonucTuru.Reddedildi)
            {
                mesaj.Reddedildi(sonuc.Mesaj, Simdi);
                if (recete.Durum == ReceteDurumu.GidenKutusunda)
                {
                    recete.Reddet(sonuc.Mesaj, Simdi);
                }
                reddedilen++;
            }
            else
            {
                mesaj.DenemeBasarisiz(sonuc.Mesaj, Simdi);
                baglantiHatasi = sonuc.Mesaj;
            }
            await _receteler.GuncelleAsync(recete, iptal);
            if (!await KaydetAsync(mesaj, iptal))
            {
                break;
            }
            if (baglantiHatasi is not null)
            {
                break;
            }
        }
        return new GidenKutusuGonderimSonucu(gonderilen, reddedilen, await _giden.BekleyenSayisiAsync(iptal), baglantiHatasi);
    }

    private async Task<bool> KaydetAsync(GidenMesaj mesaj, CancellationToken iptal)
    {
        await _giden.GuncelleAsync(mesaj, iptal);
        try
        {
            await _giden.KaydetAsync(iptal);
            return true;
        }
        catch (EszamanlilikHatasi)
        {
            return false;
        }
    }
}
