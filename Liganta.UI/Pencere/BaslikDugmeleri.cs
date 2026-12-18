using System.Drawing.Drawing2D;

namespace Liganta.UI.Pencere;

internal sealed class BaslikDugmeleri : Control
{
    private const int DugmeGenisligi = 46;
    private static readonly Color KapatZemini = Color.FromArgb(0xC4, 0x2B, 0x1C);

    private readonly Form _form;
    private Color _zemin = SystemColors.Control;
    private Color _yazi = SystemColors.ControlText;
    private int _ustunde;
    private int _basili;
    private bool _etkin = true;

    public BaslikDugmeleri(Form form)
    {
        _form = form;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
    }

    public IReadOnlyList<int> Kodlar
    {
        get
        {
            var kodlar = new List<int>(3);
            if (_form.ControlBox && _form.MinimizeBox)
            {
                kodlar.Add(Yerel.HtMinButton);
            }
            if (_form.ControlBox && _form.MaximizeBox && _form.FormBorderStyle is FormBorderStyle.Sizable or FormBorderStyle.SizableToolWindow)
            {
                kodlar.Add(Yerel.HtMaxButton);
            }
            if (_form.ControlBox)
            {
                kodlar.Add(Yerel.HtClose);
            }
            return kodlar;
        }
    }

    public int DugmeEni => Ol(DugmeGenisligi);

    public void RenkleriAyarla(Color zemin, Color yazi)
    {
        _zemin = zemin;
        _yazi = yazi;
        BackColor = zemin;
        Invalidate();
    }

    public void DurumuAyarla(int ustunde, int basili, bool etkin)
    {
        if (_ustunde == ustunde && _basili == basili && _etkin == etkin)
        {
            return;
        }
        _ustunde = ustunde;
        _basili = basili;
        _etkin = etkin;
        Invalidate();
    }

    public int KodBul(Point ekranNoktasi)
    {
        if (!Visible || !IsHandleCreated)
        {
            return 0;
        }
        var nokta = PointToClient(ekranNoktasi);
        if (!ClientRectangle.Contains(nokta))
        {
            return 0;
        }
        var kodlar = Kodlar;
        var sira = nokta.X / Math.Max(1, DugmeEni);
        return sira >= 0 && sira < kodlar.Count ? kodlar[sira] : 0;
    }

    public void BoyutuAyarla(int baslikYuksekligi) => Size = new Size(DugmeEni * Kodlar.Count, baslikYuksekligi);

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Yerel.WmNcHitTest)
        {
            m.Result = new IntPtr(Yerel.HtTransparent);
            return;
        }
        base.WndProc(ref m);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(_zemin);
        var kodlar = Kodlar;
        for (var i = 0; i < kodlar.Count; i++)
        {
            var kod = kodlar[i];
            var alan = new Rectangle(i * DugmeEni, 0, DugmeEni, Height);
            var ustunde = _ustunde == kod;
            var basili = ustunde && _basili == kod;
            var simgeRengi = _etkin ? _yazi : Karistir(_yazi, _zemin, 0.55f);
            if (ustunde)
            {
                Color zemin;
                if (kod == Yerel.HtClose)
                {
                    zemin = basili ? Karistir(KapatZemini, _zemin, 0.2f) : KapatZemini;
                    simgeRengi = Color.White;
                }
                else
                {
                    zemin = Karistir(_zemin, _yazi, basili ? 0.16f : 0.09f);
                }
                using var firca = new SolidBrush(zemin);
                g.FillRectangle(firca, alan);
            }
            SimgeCiz(g, kod, alan, simgeRengi);
        }
    }

    private void SimgeCiz(Graphics g, int kod, Rectangle alan, Color renk)
    {
        var boyut = Ol(10);
        var x = alan.Left + (alan.Width - boyut) / 2;
        var y = alan.Top + (alan.Height - boyut) / 2;
        using var kalem = new Pen(renk, Math.Max(1f, DeviceDpi / 96f));
        g.SmoothingMode = kod == Yerel.HtClose ? SmoothingMode.AntiAlias : SmoothingMode.None;
        switch (kod)
        {
            case Yerel.HtMinButton:
                g.DrawLine(kalem, x, y + boyut / 2, x + boyut, y + boyut / 2);
                break;
            case Yerel.HtMaxButton when _form.WindowState == FormWindowState.Maximized:
                var kayma = Ol(2);
                g.DrawRectangle(kalem, x, y + kayma, boyut - kayma, boyut - kayma);
                g.DrawLine(kalem, x + kayma, y, x + boyut, y);
                g.DrawLine(kalem, x + boyut, y, x + boyut, y + boyut - kayma);
                break;
            case Yerel.HtMaxButton:
                g.DrawRectangle(kalem, x, y, boyut, boyut);
                break;
            default:
                g.DrawLine(kalem, x, y, x + boyut, y + boyut);
                g.DrawLine(kalem, x + boyut, y, x, y + boyut);
                break;
        }
    }

    private int Ol(int piksel) => (int)Math.Round(piksel * DeviceDpi / 96f);

    private static Color Karistir(Color a, Color b, float oran) => Color.FromArgb(
        (int)Math.Round(a.R + (b.R - a.R) * oran),
        (int)Math.Round(a.G + (b.G - a.G) * oran),
        (int)Math.Round(a.B + (b.B - a.B) * oran));
}
