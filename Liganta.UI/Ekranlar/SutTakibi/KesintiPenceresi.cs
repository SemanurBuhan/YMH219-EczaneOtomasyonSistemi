using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;

namespace Liganta.UI.Ekranlar.SutTakibi;

public sealed class KesintiPenceresi : OlcumluPencere
{
    private const string KuralYok = "Bağlı kural yok";

    private readonly DateEdit _tarih = new();
    private readonly SpinEdit _tutar = new();
    private readonly MemoEdit _gerekce = new();
    private readonly TextEdit _receteNo = new();
    private readonly ComboBoxEdit _kural = new();
    private readonly DateOnly _bugun;
    private readonly IReadOnlyList<SutKurali> _kurallar;

    public KesintiPenceresi(DateOnly bugun, IReadOnlyList<SutKurali> kurallar) : base("Kesinti ekle", 480)
    {
        ArgumentNullException.ThrowIfNull(kurallar);
        _bugun = bugun;
        _kurallar = kurallar.GroupBy(k => k.Kod).Select(g => g.OrderByDescending(k => k.GecerlilikBaslangic).First()).OrderBy(k => k.Kod).ToList();
        EtiketEkle("SGK'nın kestiği reçeteyi gerekçesiyle girin. Aynı gerekçe tekrar ederse ekranda kural önerisi çıkar.");
        EtiketEkle("Kesinti tarihi");
        _tarih.DateTime = bugun.ToDateTime(TimeOnly.MinValue);
        _tarih.Properties.MaxValue = bugun.ToDateTime(TimeOnly.MinValue);
        KutuEkle(_tarih);
        EtiketEkle("Kesilen tutar (₺)");
        _tutar.Properties.MinValue = 0;
        _tutar.Properties.MaxValue = 10000000;
        _tutar.Properties.Increment = 10;
        _tutar.Properties.MaskSettings.Set("mask", "n2");
        _tutar.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _tutar.Properties.DisplayFormat.FormatString = "N2";
        KutuEkle(_tutar);
        EtiketEkle("SGK gerekçesi (kesinti yazısındaki gibi)");
        _gerekce.Properties.MaxLength = 500;
        SatirEkle(_gerekce, _ => Ol(70));
        EtiketEkle("E-reçete numarası (isteğe bağlı)");
        _receteNo.Properties.MaxLength = 20;
        _receteNo.Properties.CharacterCasing = CharacterCasing.Upper;
        KutuEkle(_receteNo);
        EtiketEkle("İlgili kural (isteğe bağlı)");
        _kural.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _kural.Properties.Items.Add(KuralYok);
        foreach (var kural in _kurallar)
        {
            _kural.Properties.Items.Add($"{kural.Kod}: {kural.Aciklama}");
        }
        _kural.SelectedIndex = 0;
        KutuEkle(_kural);
        var kaydet = DugmeEkle("Kaydet", DialogResult.OK);
        CancelButton = DugmeEkle("Vazgeç", DialogResult.Cancel);
        AcceptButton = kaydet;
    }

    public KesintiGirdisi Girdi => new(
        DateOnly.FromDateTime(_tarih.DateTime),
        _tutar.Value,
        _gerekce.Text.Trim(),
        string.IsNullOrWhiteSpace(_receteNo.Text) ? null : _receteNo.Text.Trim(),
        _kural.SelectedIndex > 0 ? _kurallar[_kural.SelectedIndex - 1].Id : null);

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (DialogResult != DialogResult.OK)
        {
            return;
        }
        if (_tarih.EditValue is null || DateOnly.FromDateTime(_tarih.DateTime) > _bugun)
        {
            e.Cancel = !Uyar("Kesinti tarihi bugünden ileri olamaz.");
        }
        else if (_tutar.Value <= 0)
        {
            e.Cancel = !Uyar("Kesilen tutar sıfırdan büyük olmalı.");
        }
        else if (_gerekce.Text.Trim().Length < 5)
        {
            e.Cancel = !Uyar("SGK gerekçesini en az 5 karakterle yazın.");
        }
    }
}
