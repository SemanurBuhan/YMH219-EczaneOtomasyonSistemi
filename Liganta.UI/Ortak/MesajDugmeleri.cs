using DevExpress.XtraEditors;

namespace Liganta.UI.Ortak;

public static class MesajDugmeleri
{
    private const int DugmeArasi = 8;

    private const int KenarBoslugu = 16;

    public static void Ayarla(XtraMessageShowingArgs mesaj, params (DialogResult Sonuc, string Metin)[] dugmeler)
    {
        ArgumentNullException.ThrowIfNull(mesaj);
        ArgumentNullException.ThrowIfNull(dugmeler);
        foreach (var (sonuc, metin) in dugmeler)
        {
            mesaj.Buttons[sonuc].Text = metin;
        }
        var pencere = mesaj.MessageBoxForm;
        pencere.Shown += (_, _) => Genislet(pencere);
    }

    private static void Genislet(Form pencere)
    {
        var dugmeler = pencere.Controls.OfType<SimpleButton>().Where(d => d.Visible).OrderBy(d => d.Left).ToList();
        if (dugmeler.Count == 0)
        {
            return;
        }
        var ara = Olcu.Ol(pencere, DugmeArasi);
        var kenar = Olcu.Ol(pencere, KenarBoslugu);
        var genislikler = dugmeler.Select(d => Math.Max(d.Width, Olcu.DugmeGenisligi(d))).ToList();
        var toplam = genislikler.Sum() + ara * (dugmeler.Count - 1);
        var orta = (dugmeler[0].Left + dugmeler[^1].Right) / 2;
        var eksik = toplam + 2 * kenar - pencere.ClientSize.Width;
        if (eksik > 0)
        {
            pencere.SetBounds(pencere.Left - eksik / 2, pencere.Top, pencere.Width + eksik, pencere.Height);
        }
        var x = Math.Clamp(orta - toplam / 2, kenar, Math.Max(kenar, pencere.ClientSize.Width - kenar - toplam));
        for (var i = 0; i < dugmeler.Count; i++)
        {
            dugmeler[i].SetBounds(x, dugmeler[i].Top, genislikler[i], dugmeler[i].Height);
            x += genislikler[i] + ara;
        }
    }
}
