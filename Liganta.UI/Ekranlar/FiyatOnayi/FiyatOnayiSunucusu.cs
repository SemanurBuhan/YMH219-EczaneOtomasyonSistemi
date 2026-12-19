using System.Text;
using Liganta.Core.Arayuzler;
using Liganta.Core.Fiyatlar;
using Liganta.Core.Kimlik;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.FiyatOnayi;

public sealed class FiyatOnayiSunucusu
{
    private readonly IFiyatOnayiGorunumu _gorunum;
    private readonly IFiyatListesiServisi _servis;
    private readonly FiyatListesiOkuyucu _okuyucu;
    private readonly SemaphoreSlim _veriKilidi;

    private IReadOnlyList<FiyatListesiSatiri> _okunanSatirlar = [];
    private List<FiyatDegisiklikSatiri> _satirlar = [];
    private bool _mesgul;

    public FiyatOnayiSunucusu(IFiyatOnayiGorunumu gorunum, IFiyatListesiServisi servis, FiyatListesiOkuyucu okuyucu, SemaphoreSlim veriKilidi)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(servis);
        ArgumentNullException.ThrowIfNull(okuyucu);
        ArgumentNullException.ThrowIfNull(veriKilidi);
        _gorunum = gorunum;
        _servis = servis;
        _okuyucu = okuyucu;
        _veriKilidi = veriKilidi;
    }

    public const string BosListeMesaji = "Karşılaştırılacak liste yok. Depo fiyat listesi dosyasını seçin ya da listeyi kutuya yapıştırın; her satır barkod;ürün adı;fiyat biçiminde olmalıdır.";

    public const string OkumaHatasiOnerisi = "Okunamayan satırları listede düzeltip yeniden karşılaştırın.";

    public int SeciliSayisi => _satirlar.Count(s => s.Secili);

    public void Baslat()
    {
        _gorunum.DegisenleriGoster([]);
        _gorunum.BulunamayanlariGoster([]);
        _gorunum.OkumaHatalariniGoster([]);
        _gorunum.MesajGoster("Depo fiyat listesini seçin ya da yapıştırın; sonra Karşılaştır'a basın. Değişen fiyatlar burada listelenir, siz onaylamadan hiçbir fiyat değişmez.", DurumRengi.Bilgi);
        SecimiGuncelle();
    }

    public async Task DosyaIleKarsilastirAsync(string yol, CancellationToken iptal = default)
    {
        string metin;
        try
        {
            metin = await DosyaMetniniOkuAsync(yol, iptal);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            _gorunum.MesajGoster($"Dosya okunamadı. Dosyanın başka bir programda açık olmadığını kontrol edip yeniden seçin. Ayrıntı: {hata.Message}", DurumRengi.Risk);
            return;
        }
        _gorunum.MetniGoster(metin);
        await KarsilastirAsync(metin, iptal);
    }

    public async Task KarsilastirAsync(string? metin, CancellationToken iptal = default)
    {
        if (_mesgul)
        {
            return;
        }
        if (string.IsNullOrWhiteSpace(metin))
        {
            _satirlar = [];
            _okunanSatirlar = [];
            _gorunum.DegisenleriGoster([]);
            _gorunum.BulunamayanlariGoster([]);
            _gorunum.OkumaHatalariniGoster([]);
            SecimiGuncelle();
            _gorunum.MesajGoster(BosListeMesaji, DurumRengi.Uyari);
            return;
        }

        var okuma = _okuyucu.Oku(metin);
        _okunanSatirlar = okuma.Satirlar;
        _gorunum.OkumaHatalariniGoster(okuma.Hatalar);

        if (okuma.Satirlar.Count == 0)
        {
            _satirlar = [];
            _gorunum.DegisenleriGoster([]);
            _gorunum.BulunamayanlariGoster([]);
            SecimiGuncelle();
            _gorunum.MesajGoster(
                okuma.HataVarMi
                    ? $"Listede okunabilen satır yok; {okuma.Hatalar.Count} satır okunamadı. Okuma hataları sekmesindeki satır numaralarına bakıp listeyi düzeltin."
                    : BosListeMesaji,
                DurumRengi.Risk);
            return;
        }

        var sonuc = await KarsilastirVeGosterAsync(okuma.Satirlar, iptal);
        if (sonuc is null)
        {
            return;
        }

        var parcalar = new List<string>
        {
            sonuc.Degisenler.Count == 0
                ? "Fiyatı değişen ürün yok."
                : $"{sonuc.Degisenler.Count} ürünün fiyatı değişiyor."
        };
        parcalar.Add($"{sonuc.DegismeyenSayisi} ürünün fiyatı aynı.");
        if (sonuc.Bulunamayanlar.Count > 0)
        {
            parcalar.Add($"{sonuc.Bulunamayanlar.Count} ürün stokta kayıtlı değil (Listede bulunamayanlar sekmesi).");
        }
        if (okuma.HataVarMi)
        {
            parcalar.Add($"{okuma.Hatalar.Count} satır okunamadı. {OkumaHatasiOnerisi}");
        }
        if (sonuc.Degisenler.Count > 0)
        {
            parcalar.Add("Onaylamak istemediklerinizin işaretini kaldırıp Seçilenleri onayla'ya basın.");
        }
        var renk = okuma.HataVarMi || sonuc.Bulunamayanlar.Count > 0
            ? DurumRengi.Uyari
            : sonuc.Degisenler.Count == 0 ? DurumRengi.Uygun : DurumRengi.Bilgi;
        _gorunum.MesajGoster(string.Join(' ', parcalar), renk);
    }

    public void TumunuSec(bool secili)
    {
        foreach (var satir in _satirlar)
        {
            satir.Secili = secili;
        }
        _gorunum.SecimiYenile();
        SecimiGuncelle();
    }

    public void SecimDegisti() => SecimiGuncelle();

    public const int UyaridaGosterilenEnFazlaUrun = 5;

    private bool UyarilariOnaylat(IReadOnlyList<FiyatDegisikligi> secilenler)
    {
        var uyarilar = secilenler.Select(d => d.Uyari).OfType<string>().ToList();
        if (uyarilar.Count == 0)
        {
            return true;
        }
        var satirlar = uyarilar.Take(UyaridaGosterilenEnFazlaUrun).Select(u => "• " + u).ToList();
        if (uyarilar.Count > UyaridaGosterilenEnFazlaUrun)
        {
            satirlar.Add($"• ve {uyarilar.Count - UyaridaGosterilenEnFazlaUrun} ürün daha.");
        }
        var nl = Environment.NewLine;
        return _gorunum.OnayIste(
            $"{uyarilar.Count} ürünün fiyatı uygulamadan önce kontrol edilmeli:{nl}{string.Join(nl, satirlar)}{nl}{nl}Fiyatlar doğruysa Fiyatları uygula'ya basın; yanlışsa Vazgeç ile dönüp o ürünlerin kutusunu kaldırın.",
            "Fiyatları uygula");
    }

    public async Task OnaylaAsync(CancellationToken iptal = default)
    {
        if (_mesgul)
        {
            return;
        }
        var secilenler = _satirlar.Where(s => s.Secili).Select(s => s.Degisiklik).ToList();
        if (secilenler.Count == 0)
        {
            _gorunum.MesajGoster("Onaylanacak ürün seçilmedi. Listeden en az bir ürünün kutusunu işaretleyin.", DurumRengi.Uyari);
            return;
        }
        if (!UyarilariOnaylat(secilenler))
        {
            _gorunum.MesajGoster("Fiyatlar uygulanmadı. Uyarı çıkan ürünleri kontrol edin; yanlışsa kutusunu kaldırıp yeniden onaylayın.", DurumRengi.Uyari);
            return;
        }

        FiyatUygulamaSonucu sonuc;
        _mesgul = true;
        _gorunum.EylemleriAyarla(true, false);
        _gorunum.YukleniyorGoster(true);
        try
        {
            await _veriKilidi.WaitAsync(iptal);
            try
            {
                sonuc = await _servis.UygulaAsync(secilenler, iptal);
            }
            finally
            {
                _veriKilidi.Release();
            }
        }
        catch (YetkisizIslemHatasi hata)
        {
            Bitir();
            _gorunum.MesajGoster(hata.Message, DurumRengi.Risk);
            return;
        }
        catch (OperationCanceledException)
        {
            Bitir();
            return;
        }
        catch (Exception hata)
        {
            Bitir();
            _gorunum.MesajGoster($"Fiyatlar uygulanamadı, hiçbir değişiklik yapılmadığını doğrulamak için listeyi yeniden karşılaştırın. Ayrıntı: {hata.GetBaseException().Message}", DurumRengi.Risk);
            return;
        }

        Bitir();
        await SonucuGosterAsync(sonuc, iptal);

        void Bitir()
        {
            _mesgul = false;
            _gorunum.YukleniyorGoster(false);
            SecimiGuncelle();
        }
    }

    public static string SonucMetniOlustur(FiyatUygulamaSonucu sonuc)
    {
        ArgumentNullException.ThrowIfNull(sonuc);
        var metin = $"{sonuc.UygulananSayisi} ürünün fiyatı güncellendi.";
        if (sonuc.Atlananlar.Count == 0)
        {
            return metin;
        }
        var adlar = string.Join(", ", sonuc.Atlananlar.Take(5).Select(a => a.UrunAdi));
        var fazla = sonuc.Atlananlar.Count > 5 ? $" ve {sonuc.Atlananlar.Count - 5} ürün daha" : string.Empty;
        return $"{metin} {sonuc.Atlananlar.Count} ürün atlandı: {adlar}{fazla}. Neden: ürünün fiyatı liste karşılaştırıldıktan sonra değişmiş ya da ürün silinmiş. Liste yeniden karşılaştırıldı; kalanları kontrol edip tekrar onaylayın.";
    }

    public static async Task<string> DosyaMetniniOkuAsync(string yol, CancellationToken iptal = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(yol);
        var baytlar = await File.ReadAllBytesAsync(yol, iptal);
        try
        {
            return new UTF8Encoding(false, true).GetString(baytlar);
        }
        catch (DecoderFallbackException)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(1254).GetString(baytlar);
        }
    }

    private async Task SonucuGosterAsync(FiyatUygulamaSonucu sonuc, CancellationToken iptal)
    {
        if (_okunanSatirlar.Count > 0)
        {
            var reddedilenler = _satirlar.Where(s => !s.Secili).Select(s => s.Degisiklik.UrunId).ToHashSet();
            await KarsilastirVeGosterAsync(_okunanSatirlar, iptal);
            foreach (var satir in _satirlar.Where(s => reddedilenler.Contains(s.Degisiklik.UrunId)))
            {
                satir.Secili = false;
            }
            _gorunum.SecimiYenile();
            SecimiGuncelle();
        }
        _gorunum.MesajGoster(SonucMetniOlustur(sonuc), sonuc.Atlananlar.Count > 0 ? DurumRengi.Uyari : DurumRengi.Uygun);
    }

    private async Task<FiyatKarsilastirmaSonucu?> KarsilastirVeGosterAsync(IReadOnlyList<FiyatListesiSatiri> satirlar, CancellationToken iptal)
    {
        _mesgul = true;
        _gorunum.EylemleriAyarla(true, false);
        _gorunum.YukleniyorGoster(true);
        try
        {
            FiyatKarsilastirmaSonucu sonuc;
            await _veriKilidi.WaitAsync(iptal);
            try
            {
                sonuc = await _servis.KarsilastirAsync(satirlar, iptal);
            }
            finally
            {
                _veriKilidi.Release();
            }

            _satirlar = sonuc.Degisenler.Select(d => new FiyatDegisiklikSatiri(d)).ToList();
            _gorunum.DegisenleriGoster(_satirlar);
            _gorunum.BulunamayanlariGoster(sonuc.Bulunamayanlar.Select(BulunamayanUrunSatiri.Olustur).ToList());
            return sonuc;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception hata)
        {
            _gorunum.MesajGoster($"Liste karşılaştırılamadı. Veritabanı bağlantısını kontrol edip yeniden deneyin. Ayrıntı: {hata.GetBaseException().Message}", DurumRengi.Risk);
            return null;
        }
        finally
        {
            _mesgul = false;
            _gorunum.YukleniyorGoster(false);
            SecimiGuncelle();
        }
    }

    private void SecimiGuncelle()
    {
        var secili = SeciliSayisi;
        _gorunum.SecimOzetiniGoster(secili, _satirlar.Count);
        _gorunum.EylemleriAyarla(_mesgul, !_mesgul && secili > 0);
    }
}
