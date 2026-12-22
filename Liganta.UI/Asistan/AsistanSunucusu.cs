using Liganta.Core.Arayuzler;
using Liganta.Core.Asistan;
using Liganta.Core.Isler;
using Liganta.UI.Uygulama;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Asistan;

public sealed class AsistanSunucusu
{
    public const string IsAnahtari = "asistan-soru";

    public const string HataMetni = "Bu soruyu şu an yanıtlayamadım. Biraz sonra yeniden deneyin.";

    private readonly IAsistanGorunumu _gorunum;
    private readonly IServiceScopeFactory _kapsamlar;
    private readonly IsTakipcisi _isler;
    private readonly AsistanSohbeti _sohbet = new();
    private readonly Dictionary<string, AsistanYaniti> _aciklamalar = [];

    public AsistanSunucusu(IAsistanGorunumu gorunum, IServiceScopeFactory kapsamlar, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(kapsamlar);
        ArgumentNullException.ThrowIfNull(isler);
        _gorunum = gorunum;
        _kapsamlar = kapsamlar;
        _isler = isler;
    }

    public bool MesgulMu => _isler.CalisiyorMu(IsAnahtari);

    public void Sor(string? soru)
    {
        var temiz = (soru ?? string.Empty).Trim();
        if (temiz.Length == 0 || MesgulMu)
        {
            return;
        }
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
        _sohbet.Temizle();
        _gorunum.Temizle();
    }

    private void Calistir(Func<IAsistanServisi, CancellationToken, Task<AsistanYaniti>> islem)
    {
        _gorunum.BekliyorGoster(true);
        _isler.Baslat(async iptal =>
        {
            try
            {
                await using var kapsam = _kapsamlar.CreateAsyncScope();
                var servis = kapsam.ServiceProvider.GetRequiredService<IAsistanServisi>();
                var yanit = await islem(servis, iptal);
                iptal.ThrowIfCancellationRequested();
                _gorunum.BalonEkle(AsistanBalonu.Yanittan(yanit));
            }
            catch (Exception hata) when (hata is not OperationCanceledException || !iptal.IsCancellationRequested)
            {
                HataYoneticisi.Gunluge("Asistan", hata);
                _gorunum.BalonEkle(AsistanBalonu.Bilgi(HataMetni));
            }
            finally
            {
                if (!iptal.IsCancellationRequested)
                {
                    _gorunum.BekliyorGoster(false);
                }
            }
        }, IsAnahtari);
    }
}
