using DevExpress.XtraEditors;

namespace Liganta.UI.Ortak;

public static class OnayPenceresi
{
    public static bool Sor(IWin32Window? sahip, string metin, string onayMetni, string vazgecMetni = "Vazgeç")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(metin);
        var secenekler = new XtraMessageBoxArgs
        {
            Owner = sahip as Form,
            Caption = "Liganta",
            Text = metin,
            Buttons = [DialogResult.Yes, DialogResult.No],
            Icon = SystemIcons.Question,
            DefaultButtonIndex = 1
        };
        secenekler.Showing += (_, e) => MesajDugmeleri.Ayarla(e, (DialogResult.Yes, onayMetni), (DialogResult.No, vazgecMetni));
        return XtraMessageBox.Show(secenekler) == DialogResult.Yes;
    }
}
