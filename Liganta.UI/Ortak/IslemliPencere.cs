using DevExpress.XtraEditors;
using Liganta.Core.Gunluk;
using Liganta.Core.Isler;
using Liganta.UI.Ekranlar.SutTakibi;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;

namespace Liganta.UI.Ortak;

public abstract class IslemliPencere : OlcumluPencere
{
    private readonly TemaYoneticisi _tema;
    private readonly IsTakipcisi _isler;
    private readonly LabelControl _mesaj;
    private bool _mesgul;

    protected IslemliPencere(TemaYoneticisi tema, IsTakipcisi isler, string baslik, int genislik) : base(baslik, genislik)
    {
        ArgumentNullException.ThrowIfNull(tema);
        ArgumentNullException.ThrowIfNull(isler);
        _tema = tema;
        _isler = isler;
        _mesaj = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, Visible = false };
        _mesaj.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
    }

    protected TemaPaleti Palet => _tema.Etkin;

    protected void MesajSatiriEkle() => SatirEkle(_mesaj, g => _mesaj.Text.Length == 0 ? 0 : Olcu.Yukseklik(_mesaj, g));

    protected void MesajGoster(string metin, DurumRengi renk)
    {
        _mesaj.Text = metin;
        _mesaj.Visible = metin.Length > 0;
        _mesaj.Appearance.ForeColor = _tema.DurumRenginiGetir(renk).Yazi;
        _mesaj.Appearance.Options.UseForeColor = true;
        Yerlestir();
    }

    protected virtual void MesgulDegisti(bool mesgul)
    {
    }

    protected void Calistir(Func<Task> islem, string ad)
    {
        if (_mesgul)
        {
            return;
        }
        _isler.Baslat(async iptal =>
        {
            MesgulAyarla(true);
            try
            {
                await islem();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception hata) when (!iptal.IsCancellationRequested)
            {
                if (!BilinenHatalar.KullaniciyaAitMi(hata))
                {
                    HataYoneticisi.Gunluge(Text, hata);
                }
                if (!IsDisposed)
                {
                    MesajGoster(BilinenHatalar.KullaniciyaAitMi(hata) ? hata.Message : KullaniciHataMesaji.Olustur(hata, HataYoneticisi.GunlukKlasoru), DurumRengi.Risk);
                }
            }
            finally
            {
                MesgulAyarla(false);
            }
        }, ad);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (_mesgul && DialogResult != DialogResult.OK)
        {
            e.Cancel = true;
        }
    }

    private void MesgulAyarla(bool mesgul)
    {
        _mesgul = mesgul;
        if (!IsDisposed)
        {
            MesgulDegisti(mesgul);
        }
    }
}
