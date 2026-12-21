using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.Receteler;
using Liganta.Core.Urunler;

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

    private readonly string _eReceteNo;
    private readonly ComboBoxEdit _hasta = new();
    private readonly TextEdit _hekim = new();
    private readonly TextEdit _brans = new();
    private readonly DateEdit _tarih = new();
    private readonly ComboBoxEdit _tur = new();
    private readonly ComboBoxEdit _statu = new();
    private readonly BindingList<KalemSatiri> _kalemler = [new KalemSatiri()];
    private readonly GridView _gorunum = new();

    public ElleRecetePenceresi(string eReceteNo, IReadOnlyList<HastaSecenegi> hastalar, DateOnly bugun)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eReceteNo);
        ArgumentNullException.ThrowIfNull(hastalar);
        _eReceteNo = eReceteNo.Trim().ToUpperInvariant();
        Text = $"Reçeteyi elle gir: {_eReceteNo}";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(760, 560);

        var aciklama = new LabelControl
        {
            Text = "MEDULA'ya ulaşılamadığı için e-reçete bilgilerini hastanın elindeki reçete çıktısından girin. Bağlantı dönünce reçete MEDULA'ya sırayla gönderilir.",
            Location = new Point(20, 14),
            AutoSizeMode = LabelAutoSizeMode.None,
            Size = new Size(720, 36)
        };
        aciklama.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        aciklama.Appearance.Options.UseTextOptions = true;

        _hasta.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (var hasta in hastalar)
        {
            _hasta.Properties.Items.Add(hasta);
        }
        _hasta.Properties.NullValuePrompt = hastalar.Count == 0 ? "Kayıtlı hasta yok; önce Hastalar ekranından ekleyin" : "Hastayı seçin";
        _hasta.Properties.NullValuePromptShowForEmptyValue = true;
        _hasta.SetBounds(20, 78, 350, 28);
        _hekim.SetBounds(390, 78, 170, 28);
        _brans.SetBounds(570, 78, 170, 28);
        _hekim.Properties.MaxLength = Recete.DoktorAdiEnFazlaUzunluk;
        _brans.Properties.MaxLength = Recete.DoktorBransiEnFazlaUzunluk;
        _tarih.SetBounds(20, 136, 160, 28);
        _tarih.DateTime = bugun.ToDateTime(TimeOnly.MinValue);
        _tarih.Properties.MaxValue = bugun.ToDateTime(TimeOnly.MinValue);
        _tur.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (var (_, ad) in Turler)
        {
            _tur.Properties.Items.Add(ad);
        }
        _tur.SelectedIndex = 0;
        _tur.SetBounds(200, 136, 170, 28);
        _statu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (var (_, ad) in Statuler)
        {
            _statu.Properties.Items.Add(ad);
        }
        _statu.SelectedIndex = 0;
        _statu.SetBounds(390, 136, 170, 28);

        var tablo = new GridControl();
        tablo.MainView = _gorunum;
        tablo.ViewCollection.Add(_gorunum);
        _gorunum.GridControl = tablo;
        _gorunum.OptionsView.ShowGroupPanel = false;
        _gorunum.OptionsView.ShowIndicator = false;
        _gorunum.OptionsView.NewItemRowPosition = NewItemRowPosition.Bottom;
        _gorunum.OptionsBehavior.Editable = true;
        _gorunum.RowHeight = 28;
        tablo.DataSource = _kalemler;
        _gorunum.PopulateColumns();
        var tanimlar = new Dictionary<string, (string Baslik, int Genislik)>
        {
            [nameof(KalemSatiri.IlacAdi)] = ("İlaç adı", 210),
            [nameof(KalemSatiri.EtkenMadde)] = ("Etken madde", 190),
            [nameof(KalemSatiri.Doz)] = ("Doz (2x1)", 90),
            [nameof(KalemSatiri.KutuAdedi)] = ("Kutu", 60),
            [nameof(KalemSatiri.KullanimSuresiGun)] = ("Gün", 60)
        };
        foreach (GridColumn sutun in _gorunum.Columns)
        {
            if (tanimlar.TryGetValue(sutun.FieldName, out var tanim))
            {
                sutun.Caption = tanim.Baslik;
                sutun.Width = tanim.Genislik;
            }
        }
        tablo.SetBounds(20, 196, 720, 290);

        var sil = new SimpleButton { Text = "Seçili satırı sil", Location = new Point(20, 500), Size = new Size(130, 32) };
        sil.Click += (_, _) =>
        {
            if (_gorunum.GetFocusedRow() is KalemSatiri satir && _kalemler.Count > 1)
            {
                _kalemler.Remove(satir);
            }
        };
        var kaydet = new SimpleButton { Text = "Reçeteyi kaydet", Location = new Point(510, 500), Size = new Size(130, 32) };
        kaydet.Click += (_, _) => KaydetIstendi();
        var vazgec = new SimpleButton { Text = "Vazgeç", DialogResult = DialogResult.Cancel, Location = new Point(650, 500), Size = new Size(90, 32) };

        Controls.AddRange([
            aciklama,
            new LabelControl { Text = "Hasta", Location = new Point(20, 58) }, _hasta,
            new LabelControl { Text = "Hekim", Location = new Point(390, 58) }, _hekim,
            new LabelControl { Text = "Branş", Location = new Point(570, 58) }, _brans,
            new LabelControl { Text = "Reçete tarihi", Location = new Point(20, 116) }, _tarih,
            new LabelControl { Text = "Reçete türü", Location = new Point(200, 116) }, _tur,
            new LabelControl { Text = "Hastanın statüsü", Location = new Point(390, 116) }, _statu,
            new LabelControl { Text = "İlaçlar (yeni satır için en alttaki boş satıra yazın)", Location = new Point(20, 176) }, tablo,
            sil, kaydet, vazgec]);
        CancelButton = vazgec;
    }

    public ElleReceteGirdisi? Girdi { get; private set; }

    public static string? Dogrula(HastaSecenegi? hasta, string hekim, IReadOnlyList<KalemSatiri> kalemler)
    {
        ArgumentNullException.ThrowIfNull(kalemler);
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
        if (Dogrula(hasta, _hekim.Text, kalemler) is { } hata)
        {
            XtraMessageBox.Show(this, hata, "Liganta", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        Girdi = new ElleReceteGirdisi(
            _eReceteNo,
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
