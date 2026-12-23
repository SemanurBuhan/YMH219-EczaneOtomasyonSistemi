using DevExpress.XtraEditors;
using Liganta.Core.Arayuzler;
using Liganta.Core.Asistan;
using Liganta.Core.Gunluk;
using Liganta.Core.Kimlik;
using Liganta.Core.Kurulum;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;

namespace Liganta.UI.Ekranlar.Ayarlar;

public sealed class AsistanAnahtarBolumu : UserControl
{
    private const string Aciklama =
        "Asistanın genel soruları cevaplaması için bir yapay zekâ anahtarı gerekir. Anahtar bu bilgisayarda, yalnızca sizin Windows kullanıcınızın açabileceği şifreli dosyada saklanır. Anahtar yokken hazır rehber ve hazır sorgular çalışmaya devam eder.";

    private readonly TemaYoneticisi _tema;
    private readonly IAsistanAnahtarServisi? _servis;
    private readonly LabelControl _baslik = new() { Text = "Asistan" };
    private readonly LabelControl _aciklama = new() { Text = Aciklama, AutoSizeMode = LabelAutoSizeMode.None };
    private readonly LabelControl _sonuc = new() { AutoSizeMode = LabelAutoSizeMode.None };
    private readonly List<Satir> _satirlar;

    public AsistanAnahtarBolumu(TemaYoneticisi tema, IAsistanAnahtarServisi? servis)
    {
        ArgumentNullException.ThrowIfNull(tema);
        _tema = tema;
        _servis = servis;
        Name = "AsistanAnahtarBolumu";
        Size = new Size(800, 420);
        _baslik.Appearance.Font = new Font("Segoe UI Variable Display", 14F, FontStyle.Bold);
        _baslik.Appearance.Options.UseFont = true;
        _aciklama.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _sonuc.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        Controls.AddRange([_baslik, _aciklama, _sonuc]);
        _satirlar =
        [
            new Satir(this, AsistanSaglayicisi.Groq, "Groq anahtarı"),
            new Satir(this, AsistanSaglayicisi.Gemini, "Gemini anahtarı (isteğe bağlı yedek)")
        ];
        _tema.TemaDegisti += TemaDegisti;
        RenkleriUygula();
        _satirlar.ForEach(DurumuGoster);
        Yerlestir();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Yerlestir();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tema.TemaDegisti -= TemaDegisti;
        }
        base.Dispose(disposing);
    }

    private void Yerlestir()
    {
        if (_satirlar is null)
        {
            return;
        }
        int Ol(int piksel) => Olcu.Ol(this, piksel);
        var kenar = Ol(24);
        var genislik = Math.Min(Ol(640), Math.Max(Ol(280), ClientSize.Width - kenar * 2));
        _baslik.Location = new Point(kenar, Ol(20));
        _aciklama.SetBounds(kenar, _baslik.Bottom + Ol(12), genislik, Olcu.Yukseklik(_aciklama, genislik));
        var y = _aciklama.Bottom + Ol(20);
        foreach (var satir in _satirlar)
        {
            y = satir.Yerlestir(kenar, y, genislik) + Ol(24);
        }
        _sonuc.SetBounds(kenar, y, genislik, Olcu.Yukseklik(_sonuc, genislik));
    }

    private void RenkleriUygula()
    {
        var palet = _tema.Etkin;
        Renk(_baslik, palet.Baslik);
        Renk(_aciklama, palet.IkincilMetin);
        foreach (var satir in _satirlar)
        {
            Renk(satir.Etiket, palet.Metin);
            AnaDugmeBicimi.Uygula(satir.Kaydet, palet);
        }
    }

    private static void Renk(LabelControl etiket, Color renk)
    {
        etiket.Appearance.ForeColor = renk;
        etiket.Appearance.Options.UseForeColor = true;
    }

    private void TemaDegisti(object? gonderen, EventArgs e)
    {
        RenkleriUygula();
        _satirlar.ForEach(DurumuGoster);
    }

    private void DurumuGoster(Satir satir)
    {
        var kayitli = false;
        try
        {
            kayitli = _servis?.KayitliMi(satir.Saglayici) ?? false;
        }
        catch (Exception hata) when (hata is SirDeposuHatasi or YetkisizIslemHatasi or OturumGecersizHatasi)
        {
            SonucGoster(hata.Message, DurumRengi.Risk);
        }
        satir.Durum.Text = kayitli ? "Kayıtlı" : "Kayıtlı değil";
        Renk(satir.Durum, _tema.DurumRenginiGetir(kayitli ? DurumRengi.Uygun : DurumRengi.Uyari).Yazi);
        satir.Sil.Enabled = kayitli;
        satir.Kaydet.Enabled = _servis is not null;
    }

    private void Uygula(Satir satir, Action<IAsistanAnahtarServisi> islem, string mesaj)
    {
        if (_servis is null)
        {
            return;
        }
        try
        {
            islem(_servis);
            satir.Kutu.Text = string.Empty;
            SonucGoster(mesaj, DurumRengi.Uygun);
        }
        catch (Exception hata) when (hata is AsistanAnahtarHatasi or SirDeposuHatasi or YetkisizIslemHatasi or OturumGecersizHatasi)
        {
            SonucGoster(hata.Message, DurumRengi.Risk);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            HataYoneticisi.Gunluge("Asistan anahtarı", hata);
            SonucGoster("Anahtar kaydedilemedi, dosyaya yazılamıyor. Diskte yer olduğunu kontrol edip yeniden deneyin.", DurumRengi.Risk);
        }
        DurumuGoster(satir);
        Yerlestir();
    }

    private void SonucGoster(string metin, DurumRengi renk)
    {
        _sonuc.Text = metin;
        Renk(_sonuc, _tema.DurumRenginiGetir(renk).Yazi);
    }

    private sealed class Satir
    {
        public Satir(AsistanAnahtarBolumu bolum, AsistanSaglayicisi saglayici, string ad)
        {
            Saglayici = saglayici;
            Etiket.Text = ad;
            Kutu.Name = saglayici + "Anahtari";
            Kutu.AccessibleName = ad;
            Kutu.Properties.UseSystemPasswordChar = true;
            Kutu.Properties.NullValuePrompt = "Anahtarı buraya yapıştırın";
            Kutu.Properties.MaxLength = 300;
            Kaydet.Click += (_, _) => bolum.Uygula(this, s => s.Kaydet(Saglayici, Kutu.Text), "Anahtar kaydedildi. Asistanı F1 ile açıp bir soru sorarak deneyebilirsiniz.");
            Sil.Click += (_, _) => bolum.Uygula(this, s => s.Sil(Saglayici), "Anahtar silindi.");
            bolum.Controls.AddRange([Etiket, Durum, Kutu, Kaydet, Sil]);
        }

        public AsistanSaglayicisi Saglayici { get; }

        public LabelControl Etiket { get; } = new();

        public LabelControl Durum { get; } = new();

        public TextEdit Kutu { get; } = new();

        public SimpleButton Kaydet { get; } = new() { Text = "Kaydet" };

        public SimpleButton Sil { get; } = new() { Text = "Sil" };

        public int Yerlestir(int sol, int ust, int genislik)
        {
            var bosluk = Olcu.Ol(Kutu, 8);
            var yukseklik = Olcu.DugmeYuksekligi(Kaydet);
            var kaydet = Olcu.DugmeGenisligi(Kaydet);
            var sil = Olcu.DugmeGenisligi(Sil);
            Etiket.Location = new Point(sol, ust);
            Durum.Location = new Point(Etiket.Right + bosluk * 2, ust);
            var y = Etiket.Bottom + bosluk;
            Sil.SetBounds(sol + genislik - sil, y, sil, yukseklik);
            Kaydet.SetBounds(Sil.Left - bosluk - kaydet, y, kaydet, yukseklik);
            Kutu.SetBounds(sol, y + (yukseklik - Kutu.Height) / 2, Kaydet.Left - bosluk - sol, Kutu.Height);
            return y + yukseklik;
        }
    }
}
