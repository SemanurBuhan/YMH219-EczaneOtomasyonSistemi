namespace Liganta.UI.Ortak;

public sealed class EkranKabi : Panel
{
    public const int VarsayilanEnAzYukseklik = 620;

    private bool _yerlesiyor;

    public EkranKabi(Control ekran)
    {
        ArgumentNullException.ThrowIfNull(ekran);
        Ekran = ekran;
        ekran.Dock = DockStyle.None;
        AutoScroll = true;
        Controls.Add(ekran);
    }

    public Control? Ekran { get; }

    public int EnAzYukseklik => Ekran switch
    {
        null => 0,
        IEnAzYukseklikBildiren bildiren => Math.Max(Olcu.Ol(this, VarsayilanEnAzYukseklik), bildiren.EnAzYukseklik(Width)),
        _ => Olcu.Ol(this, VarsayilanEnAzYukseklik)
    };

    public static int EkranYuksekligi(int kapYuksekligi, int enAzYukseklik) => Math.Max(kapYuksekligi, enAzYukseklik);

    protected override void OnLayout(LayoutEventArgs levent)
    {
        Yerlestir();
        base.OnLayout(levent);
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        Yerlestir();
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        Yerlestir();
    }

    private void Yerlestir()
    {
        if (_yerlesiyor || IsDisposed || Ekran is null || Height <= 0 || Width <= 0)
        {
            return;
        }
        _yerlesiyor = true;
        try
        {
            var yukseklik = EkranYuksekligi(Height, EnAzYukseklik);
            var kayar = yukseklik > Height;
            var genislik = kayar ? Width - SystemInformation.GetVerticalScrollBarWidthForDpi(DeviceDpi) : Width;
            if (!kayar)
            {
                genislik = ClientSize.Width;
            }
            var hedef = new Size(0, kayar ? yukseklik : 0);
            if (AutoScrollMinSize != hedef)
            {
                AutoScrollMinSize = hedef;
            }
            var sinir = new Rectangle(0, kayar ? AutoScrollPosition.Y : 0, Math.Max(0, genislik), kayar ? yukseklik : ClientSize.Height);
            if (Ekran.Bounds != sinir)
            {
                Ekran.Bounds = sinir;
            }
            if (AutoScroll && (HorizontalScroll.Visible || (!kayar && VerticalScroll.Visible)))
            {
                AutoScroll = false;
                AutoScroll = true;
            }
        }
        finally
        {
            _yerlesiyor = false;
        }
    }
}
