using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using Liganta.UI.Tema;

namespace Liganta.UI.Pencere;

public static class DiyalogCercevesi
{
    public static PencereCercevesi Uygula(XtraForm form, Control icerik, TemaYoneticisi? tema)
    {
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(icerik);
        var cerceve = new PencereCercevesi(form, form);
        cerceve.GecirgenYap(icerik);
        void RenkleriAl() => cerceve.RenkleriAyarla(
            LookAndFeelHelper.GetSystemColor(form.LookAndFeel, SystemColors.Control),
            LookAndFeelHelper.GetSystemColor(form.LookAndFeel, SystemColors.ControlText),
            tema?.Etkin.KaranlikMi ?? false);
        RenkleriAl();
        form.HandleCreated += (_, _) => RenkleriAl();
        if (tema is not null)
        {
            EventHandler degisti = (_, _) => RenkleriAl();
            tema.TemaDegisti += degisti;
            form.Disposed += (_, _) => tema.TemaDegisti -= degisti;
        }
        return cerceve;
    }
}
