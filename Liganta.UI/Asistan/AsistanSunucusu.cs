using Liganta.Core.Arayuzler;
using Liganta.Core.Asistan;
using Liganta.Core.Isler;
using Liganta.UI.Uygulama;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Asistan;

public sealed class AsistanSunucusu
{
    public const string IsAnahtari = "asistan-soru";

    private static readonly TimeSpan SelamBeklemesi = TimeSpan.FromMilliseconds(600);

    private static readonly TimeSpan MesajBeklemesi = TimeSpan.FromMilliseconds(700);

    private static readonly TimeSpan OzetBeklemesi = TimeSpan.FromSeconds(4);

    public const string HataMetni = "Bu soruyu şu an yanıtlayamadım. Biraz sonra yeniden deneyin.";

    private readonly IAsistanGorunumu _gorunum;
    private readonly IServiceScopeFactory _kapsamlar;
    private readonly IsTakipcisi _isler;
    private readonly SutBildirimSunucusu? _bildirimler;
    private readonly Func<bool, string> _selam;
    private readonly AsistanSohbeti _sohbet = new();
    private readonly Dictionary<string, AsistanYaniti> _aciklamalar = [];
    private CancellationTokenSource? _acilis;
    private bool _selamVerildi;
    private bool _ilkMesajVerildi;
    private bool _soruSuruyor;

    public AsistanSunucusu(IAsistanGorunumu gorunum, IServiceScopeFactory kapsamlar, IsTakipcisi isler, SutBildirimSunucusu? bildirimler, Func<bool, string> selam)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(kapsamlar);
        ArgumentNullException.ThrowIfNull(isler);
        ArgumentNullException.ThrowIfNull(selam);
        _gorunum = gorunum;
        _kapsamlar = kapsamlar;
        _isler = isler;
        _bildirimler = bildirimler;
        _selam = selam;
    }

    public bool MesgulMu => _isler.CalisiyorMu(IsAnahtari);

    public void AcilisiBaslat()
    {
        if (_acilis is not null || _soruSuruyor || !_gorunum.AcikMi || (_selamVerildi && _ilkMesajVerildi && _bildirimler is not { Sayi: > 0 }))
        {
            return;
        }
        var acilis = CancellationTokenSource.CreateLinkedTokenSource(_isler.Iptal);
        _acilis = acilis;
        _isler.Baslat(async _ =>
        {
            try
            {
                await AcilisAsync(acilis.Token);
            }
            catch (OperationCanceledException) when (acilis.IsCancellationRequested)
            {
            }
            catch (Exception hata)
            {
                HataYoneticisi.Gunluge("Asistan açılışı", hata);
                _gorunum.DusunuyorGoster(false);
            }
            finally
            {
                if (_acilis == acilis)
                {
                    _acilis = null;
                }
                acilis.Dispose();
            }
        });
    }

    private async Task AcilisAsync(CancellationToken iptal)
    {
        if (!_selamVerildi)
        {
            _gorunum.DusunuyorGoster(true);
            await Task.Delay(SelamBeklemesi, iptal);
            iptal.ThrowIfCancellationRequested();
            _gorunum.DusunuyorGoster(false);
            if (!_gorunum.AcikMi)
            {
                return;
            }
            SelamVer();
            await _gorunum.AkisiBekle().WaitAsync(iptal);
            iptal.ThrowIfCancellationRequested();
        }
        if (_bildirimler is not { } bildirimler || (_ilkMesajVerildi && bildirimler.Sayi == 0) || !_gorunum.AcikMi)
        {
            return;
        }
        _gorunum.DusunuyorGoster(true);
        await Task.WhenAll(Task.Delay(MesajBeklemesi, iptal), bildirimler.HazirligiBekleAsync(OzetBeklemesi, iptal));
        iptal.ThrowIfCancellationRequested();
        _gorunum.DusunuyorGoster(false);
        if (_gorunum.AcikMi)
        {
            DuyuruMesajiVer(bildirimler, true);
        }
    }

    private void AcilisiTamamla()
    {
        if (_acilis is not { } acilis)
        {
            return;
        }
        _acilis = null;
        acilis.Cancel();
        _gorunum.DusunuyorGoster(false);
        if (!_selamVerildi)
        {
            SelamVer();
        }
        if (_bildirimler is { } bildirimler)
        {
            DuyuruMesajiVer(bildirimler, false);
        }
    }

    private void SelamVer()
    {
        _selamVerildi = true;
        _ilkMesajVerildi = _bildirimler is null;
        _gorunum.BalonEkle(AsistanBalonu.Bilgi(_selam(_bildirimler is not null)));
    }

    private void DuyuruMesajiVer(SutBildirimSunucusu bildirimler, bool yoksaSoyle)
    {
        var okunmamislar = bildirimler.Okunmamislar;
        var sonradanMi = _ilkMesajVerildi;
        _ilkMesajVerildi = true;
        if (AsistanAcilisi.DuyuruMesaji(okunmamislar, bildirimler.Ozet, sonradanMi) is { } mesaj)
        {
            bildirimler.GosterildiIsaretle(okunmamislar);
            _gorunum.BalonEkle(AsistanBalonu.Yanittan(mesaj));
        }
        else if (!sonradanMi && yoksaSoyle)
        {
            _gorunum.BalonEkle(AsistanBalonu.Bilgi(bildirimler.YuklendiMi ? AsistanAcilisi.YeniDuyuruYokMetni : AsistanAcilisi.YardimMetni));
        }
    }

    public void Sor(string? soru)
    {
        var temiz = (soru ?? string.Empty).Trim();
        if (temiz.Length == 0 || MesgulMu)
        {
            return;
        }
        AcilisiTamamla();
        _gorunum.BalonEkle(AsistanBalonu.Kullanici(temiz));
        Calistir((servis, iptal) => servis.SorAsync(temiz, _sohbet, iptal));
    }

    public void Acikla(UyariAciklamaIstegi istek)
    {
        ArgumentNullException.ThrowIfNull(istek);
        if (MesgulMu)
        {
            return;
        }
        AcilisiTamamla();
        _gorunum.BalonEkle(AsistanBalonu.Kullanici($"Bu uyarıyı sade açıkla: {istek.Baslik}"));
        if (_aciklamalar.TryGetValue(istek.Anahtar, out var onceki))
        {
            _gorunum.BalonEkle(AsistanBalonu.Yanittan(onceki));
            return;
        }
        Calistir(async (servis, iptal) =>
        {
            var yanit = await servis.AciklaAsync(istek, iptal);
            if (yanit.Kaynak != YanitKaynagi.Cevrimdisi)
            {
                _aciklamalar[istek.Anahtar] = yanit;
            }
            return yanit;
        });
    }

    public void Temizle()
    {
        if (MesgulMu)
        {
            return;
        }
        AcilisiTamamla();
        _sohbet.Temizle();
        _gorunum.Temizle();
    }

    private void Calistir(Func<IAsistanServisi, CancellationToken, Task<AsistanYaniti>> islem)
    {
        _soruSuruyor = true;
        _gorunum.BekliyorGoster(true);
        _isler.Baslat(async iptal =>
        {
            try
            {
                await using var kapsam = _kapsamlar.CreateAsyncScope();
                var servis = kapsam.ServiceProvider.GetRequiredService<IAsistanServisi>();
                var soruZamani = _bildirimler?.Simdi;
                var yanit = await islem(servis, iptal);
                iptal.ThrowIfCancellationRequested();
                if (yanit.BekleyenSutMu && soruZamani is { } zaman)
                {
                    _bildirimler?.GosterildiIsaretle(zaman);
                }
                _gorunum.BalonEkle(AsistanBalonu.Yanittan(yanit));
            }
            catch (Exception hata) when (hata is not OperationCanceledException || !iptal.IsCancellationRequested)
            {
                HataYoneticisi.Gunluge("Asistan", hata);
                _gorunum.BalonEkle(AsistanBalonu.Bilgi(HataMetni));
            }
            finally
            {
                _soruSuruyor = false;
                if (!iptal.IsCancellationRequested)
                {
                    _gorunum.BekliyorGoster(false);
                    AcilisiBaslat();
                }
            }
        }, IsAnahtari);
    }
}
