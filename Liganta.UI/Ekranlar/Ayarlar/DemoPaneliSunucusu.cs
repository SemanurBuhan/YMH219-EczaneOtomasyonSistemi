using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler;
using Liganta.Core.Gunluk;
using Liganta.UI.Uygulama;

namespace Liganta.UI.Ekranlar.Ayarlar;

public sealed class DemoPaneliSunucusu
{
    private const string SifirlamaSorusu = "Bu programdaki BÜTÜN kayıtlar kalıcı olarak silinecek: eczane bilgileri, kullanıcılar, ürünler ve stok, satışlar, kasa, hastalar, veresiye ve işlem kaydı.\n\nYerine Kapitol Eczanesi'nin hazır demo verisi yüklenecek ve giriş ekranına dönülecek. Bu işlem geri alınamaz.";

    private readonly IDemoPaneliGorunumu _gorunum;
    private readonly ISimulatorAyarlari _ayarlar;
    private readonly IDemoVeriSifirlayici _sifirlayici;
    private readonly IOturum _oturum;
    private readonly SemaphoreSlim _kilit;
    private readonly IDenetimKurcalayici _kurcalayici;

    public DemoPaneliSunucusu(
        IDemoPaneliGorunumu gorunum,
        ISimulatorAyarlari ayarlar,
        IDemoVeriSifirlayici sifirlayici,
        IOturum oturum,
        SemaphoreSlim kilit,
        IDenetimKurcalayici kurcalayici)
    {
        _gorunum = gorunum ?? throw new ArgumentNullException(nameof(gorunum));
        _ayarlar = ayarlar ?? throw new ArgumentNullException(nameof(ayarlar));
        _sifirlayici = sifirlayici ?? throw new ArgumentNullException(nameof(sifirlayici));
        _oturum = oturum ?? throw new ArgumentNullException(nameof(oturum));
        _kilit = kilit ?? throw new ArgumentNullException(nameof(kilit));
        _kurcalayici = kurcalayici ?? throw new ArgumentNullException(nameof(kurcalayici));
    }

    public void Yukle()
    {
        _gorunum.DurumlariGoster(_ayarlar.Durumlar);
        _gorunum.SenaryoyuGoster(_ayarlar.SiradakiReceteSenaryosu);
    }

    public void SenaryoSec(ReceteSenaryosu senaryo)
    {
        if (_ayarlar.SiradakiReceteSenaryosu == senaryo)
        {
            return;
        }
        _ayarlar.SiradakiReceteSenaryosu = senaryo;
        _gorunum.BildirimGoster($"Sıradaki reçete: {senaryo.Ad()}. Henüz sorgulanmamış bir e-reçete numarası yazın.", false);
    }

    public void DurumSec(DisSistemTuru sistem, SimulatorDurumu durum)
    {
        if (_ayarlar.DurumGetir(sistem) == durum)
        {
            return;
        }
        _ayarlar.DurumAyarla(sistem, durum);
        _gorunum.BildirimGoster($"{DisSistemAdlari.SistemAdi(sistem)}: {DisSistemAdlari.DurumAdi(durum)}.", false);
    }

    public void VarsayilanaDon()
    {
        _ayarlar.VarsayilanaDon();
        _gorunum.DurumlariGoster(_ayarlar.Durumlar);
        _gorunum.SenaryoyuGoster(_ayarlar.SiradakiReceteSenaryosu);
        _gorunum.BildirimGoster("Tüm dış sistemler varsayılan durumuna döndü; sıradaki reçete rastgele.", false);
    }

    public async Task KaydiKurcalaAsync(CancellationToken iptal)
    {
        try
        {
            string mesaj;
            await _kilit.WaitAsync(iptal);
            try
            {
                mesaj = await _kurcalayici.KurcalaAsync(iptal);
            }
            finally
            {
                _kilit.Release();
            }
            _gorunum.BildirimGoster(mesaj, false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (InvalidOperationException hata)
        {
            _gorunum.BildirimGoster(hata.Message, true);
        }
        catch (Exception hata)
        {
            HataYoneticisi.Gunluge("Bir kaydı kurcala", hata);
            _gorunum.BildirimGoster(KullaniciHataMesaji.Olustur(hata, HataYoneticisi.GunlukKlasoru), true);
        }
    }

    public const int SifirlamaAdimSayisi = 4;

    public async Task VeriyiSifirlaAsync(CancellationToken iptal)
    {
        if (!_gorunum.OnayIste(SifirlamaSorusu, "Hepsini sil ve geç"))
        {
            return;
        }
        _gorunum.MesgulGoster(true);
        var adim = 0;
        var ilerleme = new Progress<string>(metin => _gorunum.BildirimGoster($"Demo verisine geçiliyor ({++adim}/{SifirlamaAdimSayisi}): {metin}…", false));
        _gorunum.BildirimGoster("Demo verisine geçiliyor; yaklaşık yarım dakika sürer, programı kapatmayın.", false);
        try
        {
            await _kilit.WaitAsync(iptal);
            try
            {
                await _sifirlayici.SifirlaAsync(_oturum.KullaniciAdi, iptal, ilerleme);
            }
            finally
            {
                _kilit.Release();
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception hata)
        {
            HataYoneticisi.Gunluge("Hazır demo verisine geç", hata);
            _gorunum.MesgulGoster(false);
            _gorunum.BildirimGoster("Demo verisine geçilemedi, kayıtlarınız duruyor. " + KullaniciHataMesaji.Olustur(hata, HataYoneticisi.GunlukKlasoru), true);
            return;
        }
        _gorunum.GirisEkraninaDon();
    }
}
