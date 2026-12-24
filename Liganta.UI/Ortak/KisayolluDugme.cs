using System.ComponentModel;
using DevExpress.XtraEditors;
using Liganta.UI.Tema;

namespace Liganta.UI.Ortak;

public class KisayolluDugme : SimpleButton
{
    private string _kisayol = string.Empty;

    [DefaultValue("")]
    public string Kisayol
    {
        get => _kisayol;
        set
        {
            _kisayol = value ?? string.Empty;
            Invalidate();
        }
    }

    public int IstenenGenislik()
    {
        var yazi = Appearance.GetFont();
        var metin = TextRenderer.MeasureText(Text ?? string.Empty, yazi, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
        var bosluk = (int)Math.Round(16 * DeviceDpi / 96f);
        if (_kisayol.Length == 0)
        {
            return (int)Math.Ceiling(metin * 1.08) + bosluk * 2;
        }
        using var kucuk = YaziBoyutu.Kucuk(yazi, yazi.Style & ~FontStyle.Bold);
        var rozet = TextRenderer.MeasureText(_kisayol, kucuk, Size.Empty, TextFormatFlags.NoPadding).Width + 12 + 10;
        return (int)Math.Ceiling(metin * 1.08) + (rozet + bosluk / 2) * 2 + bosluk;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_kisayol.Length == 0)
        {
            return;
        }
        var renk = Enabled
            ? Appearance.GetForeColor()
            : DevExpress.Skins.CommonSkins.GetSkin(LookAndFeel).Colors.GetColor(DevExpress.Skins.CommonColors.DisabledText);
        using var yazi = YaziBoyutu.Kucuk(Font, Font.Style & ~FontStyle.Bold);
        var olcu = TextRenderer.MeasureText(e.Graphics, _kisayol, yazi, Size.Empty, TextFormatFlags.NoPadding);
        var genislik = olcu.Width + 12;
        var yukseklik = olcu.Height + 4;
        var kutu = new Rectangle(Width - genislik - 10, (Height - yukseklik) / 2, genislik, yukseklik);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var yol = new System.Drawing.Drawing2D.GraphicsPath();
        const int yaricap = 5;
        yol.AddArc(kutu.Left, kutu.Top, yaricap * 2, yaricap * 2, 180, 90);
        yol.AddArc(kutu.Right - yaricap * 2, kutu.Top, yaricap * 2, yaricap * 2, 270, 90);
        yol.AddArc(kutu.Right - yaricap * 2, kutu.Bottom - yaricap * 2, yaricap * 2, yaricap * 2, 0, 90);
        yol.AddArc(kutu.Left, kutu.Bottom - yaricap * 2, yaricap * 2, yaricap * 2, 90, 90);
        yol.CloseFigure();
        using var kalem = new Pen(renk);
        e.Graphics.DrawPath(kalem, yol);
        TextRenderer.DrawText(e.Graphics, _kisayol, yazi, kutu, renk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}
