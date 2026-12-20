using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Hastalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Zaman;

namespace Liganta.Core.Sms;

public sealed class SmsServisi : ISmsServisi
{
    private readonly ISmsMesajRepository _mesajlar;
    private readonly IHastaRepository _hastalar;
    private readonly IKronikIlacRepository _ilaclar;
    private readonly ISmsGonderici _gonderici;
    private readonly IYetkiDenetleyici _yetki;
    private readonly IOturum _oturum;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;

    public SmsServisi(
        ISmsMesajRepository mesajlar,
        IHastaRepository hastalar,
        IKronikIlacRepository ilaclar,
        ISmsGonderici gonderici,
        IYetkiDenetleyici yetki,
        IOturum oturum,
        TimeProvider saat,
        IDenetimKaydedici denetim)
    {
        ArgumentNullException.ThrowIfNull(mesajlar);
        ArgumentNullException.ThrowIfNull(hastalar);
        ArgumentNullException.ThrowIfNull(ilaclar);
        ArgumentNullException.ThrowIfNull(gonderici);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _mesajlar = mesajlar;
        _hastalar = hastalar;
        _ilaclar = ilaclar;
        _gonderici = gonderici;
        _yetki = yetki;
        _oturum = oturum;
        _saat = saat;
        _denetim = denetim;
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    public async Task<SmsMesaji> HatirlatmaGonderAsync(Guid hastaId, SmsSablonTuru tur, DateOnly? tarih, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Hastalar);
        var hasta = await _hastalar.GetirAsync(hastaId, iptal) ?? throw new SmsHatasi("Hasta bulunamadı. Listeyi yenileyip tekrar deneyin.");
        if (!hasta.Aktif)
        {
            throw new SmsHatasi($"{hasta.KisaAd} pasif kayıtlı; SMS gönderilemez.");
        }
        if (hasta.Telefon is not { } telefon)
        {
            throw new SmsHatasi($"{hasta.KisaAd} için telefon kayıtlı değil. Bilgileri düzenleyip telefonu ekleyin.");
        }
        if (!hasta.SmsIzni)
        {
            throw new SmsHatasi($"{hasta.KisaAd} SMS izni vermemiş. Hasta onaylarsa Bilgileri düzenle'den SMS iznini açın.");
        }

        var metin = SmsSablonlari.Metin(tur, hasta.AdSoyad, tarih);
        var mesaj = new SmsMesaji(hastaId, telefon.Deger, tur, metin, Simdi, _oturum.KullaniciId);
        await _mesajlar.EkleAsync(mesaj, iptal);
        await _mesajlar.KaydetAsync(iptal);

        try
        {
            var sonuc = await _gonderici.GonderAsync(telefon.Deger, metin, iptal);
            if (sonuc.Basarili)
            {
                mesaj.GonderildiIsaretle(Simdi);
            }
            else
            {
                mesaj.HataIsaretle(sonuc.HataNedeni ?? "Mesaj gönderilemedi.");
            }
        }
        catch (SmsHatasi hata)
        {
            mesaj.HataIsaretle(hata.Message);
        }
        await _mesajlar.GuncelleAsync(mesaj, iptal);
        await _mesajlar.KaydetAsync(iptal);
        var durum = mesaj.Durum == SmsDurumu.Gonderildi ? "gönderildi" : $"gönderilemedi ({mesaj.HataNedeni})";
        await _denetim.KaydetAsync(DenetimIslemi.SmsGonderildi, $"{hasta.KisaAd} için {SablonAdi(tur)} SMS'i {durum}.", iptal);
        return mesaj;
    }

    public async Task<SmsMesaji> KronikIlacHatirlatmasiGonderAsync(Guid kronikIlacId, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Hastalar);
        var ilac = await _ilaclar.GetirAsync(kronikIlacId, iptal) ?? throw new SmsHatasi("Kronik ilaç kaydı bulunamadı. Listeyi yenileyin.");
        return ilac.RaporBitisTarihi is { } rapor && rapor < ilac.TahminiBitis
            ? await HatirlatmaGonderAsync(ilac.HastaId, SmsSablonTuru.RaporBitiyor, rapor, iptal)
            : await HatirlatmaGonderAsync(ilac.HastaId, SmsSablonTuru.IlacBitiyor, ilac.TahminiBitis, iptal);
    }

    public async Task<IReadOnlyList<SmsGonderilenSatiri>> GonderilenleriGetirAsync(int enFazla = 100, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Hastalar);
        var mesajlar = await _mesajlar.SonMesajlariGetirAsync(enFazla, iptal);
        var adlar = await _hastalar.AdlariGetirAsync(mesajlar.Select(m => m.HastaId).Distinct().ToList(), iptal);
        return mesajlar
            .OrderByDescending(m => m.OlusturmaZamani)
            .Select(m => new SmsGonderilenSatiri(m.Id, m.HastaId, adlar.GetValueOrDefault(m.HastaId, "Silinmiş kayıt"), m.Sablon, m.Metin, m.Durum, m.GonderimZamani ?? m.OlusturmaZamani, m.HataNedeni))
            .ToList();
    }

    public async Task<bool> GelenYanitiIsleAsync(string telefon, string metin, CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Hastalar);
        if (!IptalMi(metin))
        {
            return false;
        }
        var numara = TelefonNumarasi.Olustur(telefon);
        var adaylar = await _hastalar.AraAsync(numara.Deger, 10, iptal);
        var kapatilan = 0;
        foreach (var hasta in adaylar.Where(h => h.SmsIzni && h.Telefon == numara))
        {
            hasta.SmsIzniDegistir(false);
            await _hastalar.GuncelleAsync(hasta, iptal);
            kapatilan++;
            await _hastalar.KaydetAsync(iptal);
            await _denetim.KaydetAsync(DenetimIslemi.SmsIzniDegistirildi, $"{hasta.KisaAd} IPTAL yanıtı verdi, SMS izni kapatıldı.", iptal);
        }
        return kapatilan > 0;
    }

    private static bool IptalMi(string? metin)
    {
        var temiz = (metin ?? string.Empty).Trim().ToUpperInvariant().Replace('İ', 'I');
        return temiz == SmsSablonlari.IptalKelimesi;
    }

    private static string SablonAdi(SmsSablonTuru tur) => tur switch
    {
        SmsSablonTuru.RaporBitiyor => "rapor bitiyor",
        SmsSablonTuru.IlacBitiyor => "ilaç bitiyor",
        _ => "emanet hazır"
    };
}
