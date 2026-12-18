using Liganta.UI.Menu;

namespace Liganta.UI.Ortak;

public partial class AltEkranKabugu : UserControl, IEkranKisayollari
{
    private Control? _icerik;

    public AltEkranKabugu()
    {
        InitializeComponent();
    }

    public event EventHandler? GeriIstendi;

    public void IcerikBagla(Control icerik, string geriMetni)
    {
        ArgumentNullException.ThrowIfNull(icerik);
        _icerik = icerik;
        geriDugmesi.Text = $"\u2039  {geriMetni}";
        icerik.Dock = DockStyle.Fill;
        icerikPaneli.Controls.Add(icerik);
    }

    public bool KisayolIsle(Keys tus) => _icerik is IEkranKisayollari kisayollar && kisayollar.KisayolIsle(tus);

    private void GeriDugmesiTiklandi(object? gonderen, EventArgs e) => GeriIstendi?.Invoke(this, EventArgs.Empty);
}
