using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.Receteler;
using Liganta.Core.Urunler;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.ReceteKarsilama;

public sealed class ElleRecetePenceresi : XtraForm
{
    public sealed class KalemSatiri
    {
        public string IlacAdi { get; set; } = string.Empty;

        public string EtkenMadde { get; set; } = string.Empty;

        public string Doz { get; set; } = "1x1";

        public int KutuAdedi { get; set; } = 1;

        public int KullanimSuresiGun { get; set; } = 30;
    }

    private static readonly (ReceteTuru Tur, string Ad)[] Turler =
    [
        (ReceteTuru.Normal, "Normal"),
        (ReceteTuru.Kirmizi, "Kırmızı"),
        (ReceteTuru.Yesil, "Yeşil"),
        (ReceteTuru.Mor, "Mor"),
        (ReceteTuru.Turuncu, "Turuncu")
    ];

    private static readonly (KatilimStatusu Statu, string Ad)[] Statuler =
    [
        (KatilimStatusu.Calisan, "Çalışan"),
        (KatilimStatusu.Emekli, "Emekli"),
        (KatilimStatusu.Muaf, "Muaf")
    ];

    private readonly TextEdit _eReceteNo = new();
    private readonly LabelControl _eReceteNoEtiketi = new() { Text = "E-reçete no" };
    private readonly ComboBoxEdit _hasta = new();
    private readonly TextEdit _hekim = new();
    private readonly TextEdit _brans = new();
    private readonly DateEdit _tarih = new();
    private readonly ComboBoxEdit _tur = new();
    private readonly ComboBoxEdit _statu = new();
    private readonly BindingList<KalemSatiri> _kalemler = [new KalemSatiri()];
    private readonly GridView _gorunum = new();
    private readonly GridControl _tablo = new();
    private readonly LabelControl _aciklama = new();
    private readonly LabelControl _hastaEtiketi = new() { Text = "Hasta" };
    private readonly LabelControl _hekimEtiketi = new() { Text = "Hekim" };
    private readonly LabelControl _bransEtiketi = new() { Text = "Branş" };
    private readonly LabelControl _tarihEtiketi = new() { Text = "Reçete tarihi" };
    private readonly LabelControl _turEtiketi = new() { Text = "Reçete türü" };
    private readonly LabelControl _statuEtiketi = new() { Text = "Hastanın statüsü" };
    private readonly LabelControl _ilaclarEtiketi = new() { Text = "İlaçlar (yeni satır için en alttaki boş satıra yazın)" };
    private readonly SimpleButton _sil = new() { Text = "Seçili satırı sil" };
    private readonly SimpleButton _kaydet = new() { Text = "Reçeteyi kaydet" };
    private readonly SimpleButton _vazgec = new() { Text = "Vazgeç" };

    public ElleRecetePenceresi(string? eReceteNo, IReadOnlyList<HastaSecenegi> hastalar, DateOnly bugun, bool medulaYok)
    {
        ArgumentNullException.ThrowIfNull(hastalar);
        _eReceteNo.Text = eReceteNo?.Trim().ToUpperInvariant() ?? string.Empty;
        _eReceteNo.Properties.MaxLength = EReceteBicimi.EnFazlaGirisUzunlugu;
        _eReceteNo.Properties.CharacterCasing = CharacterCasing.Upper;
        _eReceteNo.Properties.NullValuePrompt = "Reçete çıktısındaki numara";
        _eReceteNo.Properties.NullValuePromptShowForEmptyValue = true;
        Text = "Reçeteyi elle gir";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;

        _aciklama.Text = medulaYok
            ? "MEDULA'ya ulaşılamadığı için e-reçete bilgilerini hastanın elindeki reçete çıktısından girin. Bağlantı dönünce reçete MEDULA'ya sırayla gönderilir."
            : "E-reçete bilgilerini hastanın elindeki reçete çıktısından girin. Kaydedince kutuları okutup reçeteyi her zamanki gibi MEDULA'ya gönderirsiniz.";
        _aciklama.AutoSizeMode = LabelAutoSizeMode.None;
        _aciklama.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _aciklama.Appearance.Options.UseTextOptions = true;

        _hasta.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (var hasta in hastalar)
        {
            _hasta.Properties.Items.Add(hasta);
        }
        _hasta.Properties.NullValuePrompt = hastalar.Count == 0 ? "Kayıtlı hasta yok; önce Hastalar ekranından ekleyin" : "Hastayı seçin";
        _hasta.Properties.NullValuePromptShowForEmptyValue = true;
        _hekim.Properties.MaxLength = Recete.DoktorAdiEnFazlaUzunluk;
        _brans.Properties.MaxLength = Recete.DoktorBransiEnFazlaUzunluk;
        _tarih.DateTime = bugun.ToDateTime(TimeOnly.MinValue);
        _tarih.Properties.MaxValue = bugun.ToDateTime(TimeOnly.MinValue);
        _tur.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (var (_, ad) in Turler)
        {
            _tur.Properties.Items.Add(ad);
        }
        _tur.SelectedIndex = 0;
        _statu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (var (_, ad) in Statuler)
        {
            _statu.Properties.Items.Add(ad);
        }
        _statu.SelectedIndex = 0;

        _tablo.MainView = _gorunum;
        _tablo.ViewCollection.Add(_gorunum);
        _gorunum.GridControl = _tablo;
        _gorunum.OptionsBehavior.AutoPopulateColumns = false;
        _gorunum.OptionsView.ShowGroupPanel = false;
        _gorunum.OptionsView.ShowIndicator = false;
        _gorunum.OptionsView.ColumnAutoWidth = true;
        _gorunum.OptionsView.ColumnHeaderAutoHeight = DevExpress.Utils.DefaultBoolean.True;
        _gorunum.Appearance.HeaderPanel.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _gorunum.Appearance.HeaderPanel.Options.UseTextOptions = true;
        _gorunum.OptionsView.NewItemRowPosition = NewItemRowPosition.Bottom;
        _gorunum.OptionsBehavior.Editable = true;
        var basliklar = _gorunum.Appearance.HeaderPanel.GetFont();
        foreach (var (alan, baslik, ornek, sabit) in new[]
        {
            (nameof(KalemSatiri.IlacAdi), "İlaç adı", string.Empty, false),
            (nameof(KalemSatiri.EtkenMadde), "Etken madde", string.Empty, false),
            (nameof(KalemSatiri.Doz), "Doz (ör. 2x1)", "Doz (ör. 2x1)", true),
            (nameof(KalemSatiri.KutuAdedi), "Kutu", "Kutu 99", true),
            (nameof(KalemSatiri.KullanimSuresiGun), "Kullanım süresi (gün)", "Kullanım süresi", true)
        })
        {
            var sutun = _gorunum.Columns.AddVisible(alan, baslik);
            if (sabit)
            {
                var genislik = Olcu.Genislik(ornek, basliklar) + Olcu.Ol(this, 24);
                sutun.MinWidth = genislik;
                sutun.Width = genislik;
                sutun.OptionsColumn.FixedWidth = true;
            }
            else
            {
                sutun.MinWidth = Olcu.Ol(this, 120);
                sutun.Width = Olcu.Ol(this, 220);
            }
        }
        _tablo.DataSource = _kalemler;

        _sil.Click += (_, _) =>
        {
            if (_gorunum.GetFocusedRow() is KalemSatiri satir && _kalemler.Count > 1)
            {
                _kalemler.Remove(satir);
            }
        };
        _kaydet.Click += (_, _) => KaydetIstendi();
        _vazgec.DialogResult = DialogResult.Cancel;

        Controls.AddRange([_aciklama, _eReceteNoEtiketi, _eReceteNo, _hastaEtiketi, _hasta, _hekimEtiketi, _hekim, _bransEtiketi, _brans, _tarihEtiketi, _tarih,
            _turEtiketi, _tur, _statuEtiketi, _statu, _ilaclarEtiketi, _tablo, _sil, _kaydet, _vazgec]);
        CancelButton = _vazgec;
        Yerlestir(hastalar);
    }

    private void Yerlestir(IReadOnlyList<HastaSecenegi> hastalar)
    {
        var ic = Olcu.Ol(this, 20);
        var bosluk = Olcu.Ol(this, 16);
        var hastaFontu = Olcu.Yazi(_hasta);
        var enGenisHasta = hastalar.Count == 0 ? 0 : hastalar.Max(h => Olcu.Genislik(h.ToString(), hastaFontu)) + Olcu.Ol(this, 48);
        var genislik = Math.Clamp(Math.Max(Olcu.Ol(this, 720), enGenisHasta), Olcu.Ol(this, 720), Olcu.Ol(this, 960));
        var sutun = (genislik - 2 * bosluk) / 3;
        var y = ic;

        var aciklamaYuk = Olcu.Yukseklik(_aciklama, genislik);
        _aciklama.SetBounds(ic, y, genislik, aciklamaYuk);
        y += aciklamaYuk + Olcu.Ol(this, 12);

        int Alan(LabelControl etiket, Control duzenleyici, int x, int satirY, int gen)
        {
            var etiketYuk = Olcu.SatirYuksekligi(Olcu.Yazi(etiket));
            etiket.AutoSizeMode = LabelAutoSizeMode.None;
            etiket.SetBounds(x, satirY, gen, etiketYuk);
            duzenleyici.SetBounds(x, satirY + etiketYuk + Olcu.Ol(this, 2), gen, duzenleyici.Height);
            return etiketYuk + Olcu.Ol(this, 2) + duzenleyici.Height;
        }

        var noSatiri = Alan(_eReceteNoEtiketi, _eReceteNo, ic, y, sutun);
        Alan(_hastaEtiketi, _hasta, ic + sutun + bosluk, y, genislik - sutun - bosluk);
        y += noSatiri + Olcu.Ol(this, 12);
        var satir = Alan(_hekimEtiketi, _hekim, ic, y, sutun);
        Alan(_bransEtiketi, _brans, ic + sutun + bosluk, y, sutun);
        Alan(_tarihEtiketi, _tarih, ic + 2 * (sutun + bosluk), y, sutun);
        y += satir + Olcu.Ol(this, 12);
        satir = Alan(_turEtiketi, _tur, ic, y, sutun);
        Alan(_statuEtiketi, _statu, ic + sutun + bosluk, y, sutun);
        y += satir + Olcu.Ol(this, 16);

        var ilaclarYuk = Olcu.Yukseklik(_ilaclarEtiketi, genislik);
        _ilaclarEtiketi.AutoSizeMode = LabelAutoSizeMode.None;
        _ilaclarEtiketi.SetBounds(ic, y, genislik, ilaclarYuk);
        y += ilaclarYuk + Olcu.Ol(this, 4);
        var tabloYuk = Olcu.Ol(this, 240);
        _tablo.SetBounds(ic, y, genislik, tabloYuk);
        y += tabloYuk + Olcu.Ol(this, 16);

        var dugmeYuk = new[] { _sil, _kaydet, _vazgec }.Max(Olcu.DugmeYuksekligi);
        var vazgecGen = Olcu.DugmeGenisligi(_vazgec);
        var kaydetGen = Olcu.DugmeGenisligi(_kaydet);
        _sil.SetBounds(ic, y, Olcu.DugmeGenisligi(_sil), dugmeYuk);
        _vazgec.SetBounds(ic + genislik - vazgecGen, y, vazgecGen, dugmeYuk);
        _kaydet.SetBounds(ic + genislik - vazgecGen - Olcu.Ol(this, 8) - kaydetGen, y, kaydetGen, dugmeYuk);
        y += dugmeYuk + ic;
        ClientSize = new Size(genislik + 2 * ic, y);
    }

    public ElleReceteGirdisi? Girdi { get; private set; }

    public static string? Dogrula(string? eReceteNo, HastaSecenegi? hasta, string hekim, IReadOnlyList<KalemSatiri> kalemler)
    {
        ArgumentNullException.ThrowIfNull(kalemler);
        try
        {
            Recete.EReceteNoDogrula(eReceteNo);
        }
        catch (ReceteHatasi hata)
        {
            return hata.Message;
        }
        if (hasta is null)
        {
            return "Hastayı seçin. Hasta kayıtlı değilse önce Hastalar ekranından ekleyin.";
        }
        if (string.IsNullOrWhiteSpace(hekim))
        {
            return "Reçeteyi yazan hekimin adını yazın.";
        }
        var dolu = kalemler.Where(k => !string.IsNullOrWhiteSpace(k.IlacAdi)).ToList();
        if (dolu.Count == 0)
        {
            return "En az bir ilaç yazın.";
        }
        var eksik = dolu.FirstOrDefault(k => string.IsNullOrWhiteSpace(k.EtkenMadde) || string.IsNullOrWhiteSpace(k.Doz) || k.KutuAdedi <= 0 || k.KullanimSuresiGun <= 0);
        return eksik is null ? null : $"{eksik.IlacAdi} satırında etken madde, doz, kutu ve gün dolu olmalı; kutu ve gün sıfırdan büyük olmalı.";
    }

    private void KaydetIstendi()
    {
        _gorunum.CloseEditor();
        _gorunum.UpdateCurrentRow();
        var hasta = _hasta.SelectedItem as HastaSecenegi;
        var kalemler = _kalemler.ToList();
        if (Dogrula(_eReceteNo.Text, hasta, _hekim.Text, kalemler) is { } hata)
        {
            XtraMessageBox.Show(this, hata, "Liganta", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        Girdi = new ElleReceteGirdisi(
            Recete.EReceteNoDogrula(_eReceteNo.Text),
            hasta!.Id,
            _hekim.Text.Trim(),
            string.IsNullOrWhiteSpace(_brans.Text) ? null : _brans.Text.Trim(),
            DateOnly.FromDateTime(_tarih.DateTime),
            Turler[Math.Max(0, _tur.SelectedIndex)].Tur,
            Statuler[Math.Max(0, _statu.SelectedIndex)].Statu,
            kalemler.Where(k => !string.IsNullOrWhiteSpace(k.IlacAdi))
                .Select(k => new ElleReceteKalemi(k.IlacAdi.Trim(), k.EtkenMadde.Trim(), null, k.Doz.Trim(), k.KutuAdedi, k.KullanimSuresiGun))
                .ToList());
        DialogResult = DialogResult.OK;
    }
}
