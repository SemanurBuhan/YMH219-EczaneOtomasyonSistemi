using System.Drawing.Drawing2D;
using System.Reflection;
using System.Text;
using DevExpress.Utils.Svg;

namespace Liganta.UI.Kaynaklar;

public static class Simgeler
{
    private const string LigantaSimgeKaynagi = "liganta-simge.svg";

    private const string LigantaKucukSimgeKaynagi = "liganta-simge-kucuk.svg";

    public static SvgImage LigantaSimgesi(int boyut = 36)
    {
        var kaynak = boyut <= 32 ? LigantaKucukSimgeKaynagi : LigantaSimgeKaynagi;
        using var akis = Assembly.GetExecutingAssembly().GetManifestResourceStream(kaynak)
            ?? throw new InvalidOperationException("Liganta simgesi uygulamaya gömülü bulunamadı.");
        return SvgImage.FromStream(akis);
    }

    public const int AmblemBoyutu = 32;

    public static Bitmap CerceveliAmblem(int piksel)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(piksel, 8);
        using var akis = Assembly.GetExecutingAssembly().GetManifestResourceStream(LigantaSimgeKaynagi)
            ?? throw new InvalidOperationException("Liganta simgesi uygulamaya gömülü bulunamadı.");
        var resim = new Bitmap(piksel, piksel);
        using (var ic = SvgBitmap.FromStream(akis).Render(new Size(piksel, piksel), null))
        using (var g = Graphics.FromImage(resim))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(ic, new Rectangle(0, 0, piksel, piksel));
            var yaricap = piksel * 56f / 256f;
            var kalinlik = Math.Max(1f, piksel / 32f);
            using var yol = YuvarlakKare(new RectangleF(kalinlik / 2, kalinlik / 2, piksel - kalinlik, piksel - kalinlik), yaricap - kalinlik / 2);
            using var kalem = new Pen(Color.FromArgb(70, 0xEA, 0xF2, 0xEE), kalinlik);
            g.DrawPath(kalem, yol);
        }
        return resim;
    }

    private static GraphicsPath YuvarlakKare(RectangleF alan, float yaricap)
    {
        var yol = new GraphicsPath();
        var cap = yaricap * 2;
        yol.AddArc(alan.Left, alan.Top, cap, cap, 180, 90);
        yol.AddArc(alan.Right - cap, alan.Top, cap, cap, 270, 90);
        yol.AddArc(alan.Right - cap, alan.Bottom - cap, cap, cap, 0, 90);
        yol.AddArc(alan.Left, alan.Bottom - cap, cap, cap, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    public static SvgImage MetindenSvg(string svg)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(svg);
        return SvgImage.FromStream(new MemoryStream(Encoding.UTF8.GetBytes(svg)));
    }
}
