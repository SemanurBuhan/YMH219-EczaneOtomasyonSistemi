using DevExpress.XtraEditors;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.SutTakibi;

public abstract class SutKarti : Panel
{
    protected SutKarti()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    protected Color CerceveRengi { get; set; } = SystemColors.ControlDark;

    public abstract int Yerlestir(int genislik, bool uygula);

    public virtual void RenkleriUygula(TemaPaleti palet)
    {
        ArgumentNullException.ThrowIfNull(palet);
        BackColor = palet.Yuzey;
        CerceveRengi = palet.Cizgi;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var kalem = new Pen(CerceveRengi);
        e.Graphics.DrawRectangle(kalem, 0, 0, Width - 1, Height - 1);
    }

    protected int Ol(int piksel) => Olcu.Ol(this, piksel);

    protected static LabelControl Etiket(string metin = "", float boyut = 0, FontStyle stil = FontStyle.Regular)
    {
        var etiket = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.None };
        etiket.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        etiket.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        if (boyut > 0 || stil != FontStyle.Regular)
        {
            etiket.Appearance.Font = new Font(boyut > 0 ? "Segoe UI Variable Display" : "Segoe UI Variable Text", boyut > 0 ? boyut : 10.5F, stil);
            etiket.Appearance.Options.UseFont = true;
        }
        return etiket;
    }

    protected static void Renk(LabelControl etiket, Color yazi, Color? zemin = null)
    {
        etiket.Appearance.ForeColor = yazi;
        etiket.Appearance.Options.UseForeColor = true;
        if (zemin is { } renk)
        {
            etiket.Appearance.BackColor = renk;
            etiket.Appearance.Options.UseBackColor = true;
        }
    }

    protected static void Koy(Control kontrol, bool uygula, int x, int y, int genislik, int yukseklik)
    {
        if (uygula)
        {
            kontrol.SetBounds(x, y, Math.Max(1, genislik), Math.Max(1, yukseklik));
        }
    }

    protected int MetinKoy(LabelControl etiket, bool uygula, int x, int y, int genislik)
    {
        var yukseklik = Olcu.Yukseklik(etiket, genislik);
        Koy(etiket, uygula, x, y, genislik, yukseklik);
        return y + yukseklik;
    }

    protected int DugmeleriDiz(IReadOnlyList<SimpleButton> dugmeler, bool uygula, int x, int y, int genislik)
    {
        var gorunen = dugmeler;
        var satirX = x;
        var satirY = y;
        var satirYuk = 0;
        foreach (var dugme in gorunen)
        {
            var g = Math.Min(genislik, Olcu.DugmeGenisligi(dugme));
            var h = Olcu.DugmeYuksekligi(dugme);
            if (satirX > x && satirX + g > x + genislik)
            {
                satirX = x;
                satirY += satirYuk + Ol(8);
                satirYuk = 0;
            }
            Koy(dugme, uygula, satirX, satirY, g, h);
            satirX += g + Ol(8);
            satirYuk = Math.Max(satirYuk, h);
        }
        return gorunen.Count == 0 ? y : satirY + satirYuk;
    }
}
