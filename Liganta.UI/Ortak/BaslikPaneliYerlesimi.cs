using DevExpress.XtraEditors;

namespace Liganta.UI.Ortak;

public static class BaslikPaneliYerlesimi
{
    public static void Bagla(Control panel)
    {
        ArgumentNullException.ThrowIfNull(panel);
        var sonGenislik = -1;
        var yerlesiyor = false;
        void Yerlestir(bool zorla)
        {
            if (yerlesiyor || !panel.Visible || panel.Width <= 0 || (!zorla && panel.Width == sonGenislik))
            {
                return;
            }
            yerlesiyor = true;
            try
            {
                sonGenislik = panel.Width;
                var yukseklik = Hesapla(panel);
                if (panel.Height != yukseklik)
                {
                    panel.Height = yukseklik;
                }
            }
            finally
            {
                yerlesiyor = false;
            }
        }
        panel.SizeChanged += (_, _) => Yerlestir(false);
        panel.VisibleChanged += (_, _) => Yerlestir(true);
        panel.DpiChangedAfterParent += (_, _) => Yerlestir(true);
        foreach (Control cocuk in panel.Controls)
        {
            if (cocuk is LabelControl etiket)
            {
                if (etiket.AutoSizeMode == LabelAutoSizeMode.None)
                {
                    etiket.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
                    etiket.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
                }
                etiket.TextChanged += (_, _) => Yerlestir(true);
                etiket.FontChanged += (_, _) => Yerlestir(true);
            }
        }
        Yerlestir(true);
    }

    public static int Hesapla(Control panel)
    {
        ArgumentNullException.ThrowIfNull(panel);
        var icGenislik = Math.Max(1, panel.ClientSize.Width - panel.Padding.Horizontal);
        foreach (Control yan in panel.Controls)
        {
            if (yan.Visible && yan.Dock is DockStyle.Left or DockStyle.Right && yan.Controls.Count > 0)
            {
                var genislik = yan.Controls.Cast<Control>().Where(c => c.Visible).Select(c => c.Right).DefaultIfEmpty(0).Max();
                if (genislik > 0 && yan.Width != genislik)
                {
                    yan.Width = genislik;
                }
            }
        }
        panel.PerformLayout();
        var toplam = 0;
        foreach (Control cocuk in panel.Controls)
        {
            if (!cocuk.Visible)
            {
                continue;
            }
            var genislik = cocuk.Width > 0 ? cocuk.Width : icGenislik;
            switch (cocuk.Dock)
            {
                case DockStyle.Top or DockStyle.Bottom when cocuk is LabelControl { AutoSizeMode: LabelAutoSizeMode.None } etiket:
                    etiket.Height = Olcu.Yukseklik(etiket, genislik);
                    toplam += etiket.Height;
                    break;
                case DockStyle.Top or DockStyle.Bottom:
                    toplam += cocuk.Height;
                    break;
                case DockStyle.Fill when cocuk is LabelControl etiket:
                    toplam += Olcu.Yukseklik(etiket, genislik);
                    break;
            }
        }
        return panel.Padding.Vertical + toplam;
    }
}
