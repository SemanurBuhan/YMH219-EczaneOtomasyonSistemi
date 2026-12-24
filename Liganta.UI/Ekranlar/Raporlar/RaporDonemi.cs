using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Liganta.Core.Raporlar;

namespace Liganta.UI.Ekranlar.Raporlar;

internal static class RaporDonemi
{
    public const int VarsayilanGun = 7;

    public static string Metin(int gun) => gun == 1 ? "Bugün" : $"Son {gun} gün";

    public static ComboBoxEdit SecimOlustur()
    {
        var secim = new ComboBoxEdit { MinimumSize = new Size(150, 0) };
        secim.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        secim.Properties.Items.AddRange(RaporServisi.GunSecenekleri.Select(Metin).ToArray());
        secim.SelectedIndex = RaporServisi.GunSecenekleri.ToList().IndexOf(VarsayilanGun);
        return secim;
    }

    public static int Gun(ComboBoxEdit secim) => RaporServisi.GunSecenekleri[Math.Max(0, secim.SelectedIndex)];
}
