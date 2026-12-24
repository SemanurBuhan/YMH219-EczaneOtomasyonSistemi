using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.Arayuzler;
using Liganta.Core.Gunluk;
using Liganta.Core.Isler;
using Liganta.Core.Kalicilik;
using Liganta.Core.Kasalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.Kasa;

public sealed class KasaEkrani : UserControl
{
    private readonly TemaYoneticisi _tema;
    private readonly IKasaServisi _servis;
    private readonly IYetkiDenetleyici _yetki;
    private readonly SemaphoreSlim _kilit;
    private readonly IsTakipcisi _isler;

    private readonly LabelControl _baslik = new() { Text = "Kasa" };
    private readonly LabelControl _altBaslik = new();
    private readonly LabelControl _mesaj = new();
    private readonly SimpleButton _masraf = new() { Text = "Masraf ekle" };
    private readonly SimpleButton _paraYatir = new() { Text = "Para yatır" };
    private readonly SimpleButton _paraCek = new() { Text = "Para çek" };
    private readonly SimpleButton _kasaAc = new() { Text = "Kasayı aç" };
    private readonly SpinEdit _acilisNakdi = new();
    private readonly GridControl _tablo = new();
    private readonly GridView _gorunum = new();
    private readonly LabelControl _ozet = new();
    private readonly LabelControl _beklenen = new();
    private readonly SpinEdit _sayilan = new();
    private readonly SpinEdit _pos = new();
    private readonly CheckEdit _posGirildi = new() { Text = "POS toplamını da gireyim" };
    private readonly MemoEdit _not = new();
    private readonly SimpleButton _gunSonu = new() { Text = "Günü kapat ve gün sonu raporunu al" };
    private readonly LabelControl _gunSonuSonucu = new();
    private readonly PanelControl _kapaliPanel = new();
    private readonly PanelControl _acikPanel = new();

    public KasaEkrani(TemaYoneticisi tema, IKasaServisi servis, IYetkiDenetleyici yetki, SemaphoreSlim kilit, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(tema);
        ArgumentNullException.ThrowIfNull(servis);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(kilit);
        ArgumentNullException.ThrowIfNull(isler);
        _tema = tema;
        _servis = servis;
        _yetki = yetki;
        _kilit = kilit;
        _isler = isler;
        Name = "KasaEkrani";
        Size = new Size(1000, 700);
        Kur();
        _tema.TemaDegisti += TemaDegisti;
        RenkleriUygula();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode)
        {
            _isler.Baslat(YukleAsync, "kasa-yukle");
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tema.TemaDegisti -= TemaDegisti;
        }
        base.Dispose(disposing);
    }

    private static SpinEdit ParaKutusu(SpinEdit kutu)
    {
        kutu.Properties.MinValue = 0;
        kutu.Properties.MaxValue = 100000000;
        kutu.Properties.Increment = 10;
        kutu.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        kutu.Properties.DisplayFormat.FormatString = "N2";
        kutu.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        kutu.Properties.EditFormat.FormatString = "N2";
        kutu.Properties.MaskSettings.Set("mask", "n2");
        return kutu;
    }

    private void Kur()
    {
        _baslik.Appearance.Font = new Font("Segoe UI Variable Display", 18F, FontStyle.Bold);
        _baslik.Appearance.Options.UseFont = true;
        _baslik.Location = new Point(32, 20);
        _altBaslik.Location = new Point(32, 56);
        _altBaslik.AutoSizeMode = LabelAutoSizeMode.None;
        _altBaslik.Size = new Size(500, Olcu.SatirYuksekligi(Olcu.Yazi(_altBaslik)));
        _mesaj.AutoSizeMode = LabelAutoSizeMode.None;
        _mesaj.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _mesaj.Location = new Point(32, 92);
        _mesaj.Size = new Size(930, 40);
        _masraf.SetBounds(560, 20, 120, 34);
        _paraYatir.SetBounds(690, 20, 120, 34);
        _paraCek.SetBounds(820, 20, 120, 34);
        _masraf.Click += (_, _) => HareketEkle(KasaHareketTuru.Masraf);
        _paraYatir.Click += (_, _) => HareketEkle(KasaHareketTuru.ParaYatirma);
        _paraCek.Click += (_, _) => HareketEkle(KasaHareketTuru.ParaCekme);

        _kapaliPanel.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _kapaliPanel.SetBounds(32, 140, 930, 160);
        var kapaliBaslik = new LabelControl { Text = "Kasa kapalı. Açılış nakdini yazıp kasayı açın.", Location = new Point(16, 16) };
        var nakitEtiketi = new LabelControl { Text = "Açılış nakdi (₺)", Location = new Point(16, 56) };
        ParaKutusu(_acilisNakdi).SetBounds(16, 80, 220, 28);
        _kasaAc.SetBounds(250, 78, 140, 32);
        _kasaAc.Click += (_, _) => _isler.Baslat(KasaAcAsync, "kasa-ac");
        _kapaliPanel.Controls.AddRange([kapaliBaslik, nakitEtiketi, _acilisNakdi, _kasaAc]);

        _acikPanel.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _acikPanel.SetBounds(32, 140, 930, 520);
        _acikPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;

        var hareketBasligi = new LabelControl { Text = "Gün içi hareketler", Location = new Point(0, 0) };
        hareketBasligi.Appearance.Font = new Font("Segoe UI Variable Display", 12F, FontStyle.Bold);
        hareketBasligi.Appearance.Options.UseFont = true;
        _tablo.MainView = _gorunum;
        _tablo.ViewCollection.Add(_gorunum);
        _gorunum.GridControl = _tablo;
        _gorunum.OptionsBehavior.Editable = false;
        _gorunum.OptionsView.ShowGroupPanel = false;
        _gorunum.OptionsView.ShowIndicator = false;
        _gorunum.OptionsView.ColumnAutoWidth = true;
        _gorunum.RowHeight = 34;
        _tablo.SetBounds(0, 30, 570, 352);
        _tablo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        var aktarma = new DisaAktarmaCubugu { Tablo = _tablo, EkranAdi = "Kasa hareketleri", Dock = DockStyle.None };
        aktarma.SetBounds(0, 386, 570, 48);
        aktarma.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        _ozet.AutoSizeMode = LabelAutoSizeMode.None;
        _ozet.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _ozet.SetBounds(0, 438, 570, 70);
        _ozet.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;

        var kart = new PanelControl { BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Name = "gunSonuKarti" };
        kart.SetBounds(590, 0, 340, 510);
        kart.Anchor = AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom;
        var kartBaslik = new LabelControl { Text = "Günü kapat", Location = new Point(16, 14) };
        kartBaslik.Appearance.Font = new Font("Segoe UI Variable Display", 12F, FontStyle.Bold);
        kartBaslik.Appearance.Options.UseFont = true;
        _beklenen.Location = new Point(16, 48);
        var sayilanEtiketi = new LabelControl { Text = "Saydığınız nakit (₺)", Location = new Point(16, 84) };
        ParaKutusu(_sayilan).SetBounds(16, 108, 308, 28);
        _posGirildi.SetBounds(16, 148, 308, 24);
        _posGirildi.CheckedChanged += (_, _) => _pos.Enabled = _posGirildi.Checked;
        ParaKutusu(_pos).SetBounds(16, 176, 308, 28);
        _pos.Enabled = false;
        var notEtiketi = new LabelControl { Text = "Not", Location = new Point(16, 216) };
        _not.SetBounds(16, 238, 308, 70);
        _gunSonu.SetBounds(16, 320, 308, 38);
        _gunSonu.Click += (_, _) => GunSonuIstendi();
        _gunSonuSonucu.AutoSizeMode = LabelAutoSizeMode.None;
        _gunSonuSonucu.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _gunSonuSonucu.SetBounds(16, 368, 308, 130);
        kart.Controls.AddRange([kartBaslik, _beklenen, sayilanEtiketi, _sayilan, _posGirildi, _pos, notEtiketi, _not, _gunSonu, _gunSonuSonucu]);

        _acikPanel.Controls.AddRange([hareketBasligi, _tablo, aktarma, _ozet, kart]);
        Controls.AddRange([_baslik, _altBaslik, _masraf, _paraYatir, _paraCek, _mesaj, _kapaliPanel, _acikPanel]);
        _masraf.Anchor = _paraYatir.Anchor = _paraCek.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _mesaj.Anchor = _kapaliPanel.Anchor = _altBaslik.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _acikPanel.Visible = false;
        _kapaliPanel.Visible = false;
        _masraf.Enabled = _paraYatir.Enabled = _paraCek.Enabled = false;
    }

    private void RenkleriUygula()
    {
        var palet = _tema.Etkin;
        foreach (var etiket in new[] { _altBaslik, _ozet, _beklenen })
        {
            etiket.Appearance.ForeColor = palet.IkincilMetin;
            etiket.Appearance.Options.UseForeColor = true;
        }
        _baslik.Appearance.ForeColor = palet.Baslik;
        _baslik.Appearance.Options.UseForeColor = true;
        AnaDugmeBicimi.Uygula(_gunSonu, palet);
        AnaDugmeBicimi.Uygula(_kasaAc, palet);
    }

    private void TemaDegisti(object? gonderen, EventArgs e) => RenkleriUygula();

    private void MesajGoster(string metin, DurumRengi renk)
    {
        if (IsDisposed)
        {
            return;
        }
        var cift = _tema.DurumRenginiGetir(renk);
        _mesaj.Text = metin;
        _mesaj.Appearance.ForeColor = cift.Yazi;
        _mesaj.Appearance.Options.UseForeColor = true;
    }

    private void HatayiGoster(Exception hata)
    {
        var mesaj = hata switch
        {
            KasaHatasi or YetkisizIslemHatasi or OturumGecersizHatasi or ArgumentException => hata.Message,
            _ => KullaniciHataMesaji.Olustur(hata, HataYoneticisi.GunlukKlasoru)
        };
        if (hata is not (KasaHatasi or YetkisizIslemHatasi or OturumGecersizHatasi or ArgumentException))
        {
            HataYoneticisi.Gunluge("Kasa", hata);
        }
        MesajGoster(mesaj, DurumRengi.Risk);
    }

    private async Task<T> KilitliAsync<T>(Func<Task<T>> is_)
    {
        await _kilit.WaitAsync(_isler.Iptal);
        try
        {
            return await is_();
        }
        finally
        {
            _kilit.Release();
        }
    }

    private async Task YukleAsync(CancellationToken iptal)
    {
        try
        {
            var oturum = await KilitliAsync(() => _servis.AcikKasaGetirAsync(_isler.Iptal));
            if (!IsDisposed)
            {
                Goster(oturum);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata) when (!iptal.IsCancellationRequested)
        {
            HatayiGoster(hata);
        }
    }

    private void Goster(KasaOturumu? oturum)
    {
        var gunSonuYetkisi = _yetki.YetkisiVarMi(Yetki.KasaRaporlari);
        _kapaliPanel.Visible = oturum is null;
        _acikPanel.Visible = oturum is not null;
        _masraf.Enabled = _paraYatir.Enabled = oturum is not null;
        _paraCek.Enabled = oturum is not null && gunSonuYetkisi;
        if (oturum is null)
        {
            _altBaslik.Text = "Bugün kasa açılmadı.";
            MesajGoster("Satış yapmadan önce kasayı açın.", DurumRengi.Bilgi);
            return;
        }

        var acilis = TurkiyeSaati.Yerel(oturum.AcilisZamani);
        _altBaslik.Text = $"Kasa {acilis:HH:mm} saatinde {Para.Metin(oturum.AcilisNakdi)} ile açıldı." + (oturum.OtomatikAcildi ? " (Satış sırasında kendiliğinden açıldı.)" : string.Empty);
        _gorunum.GridControl.DataSource = oturum.Hareketler
            .OrderByDescending(h => h.Tarih)
            .Select(h => new HareketSatiri(TurkiyeSaati.Yerel(h.Tarih).ToString("HH:mm"), h.TurAdi, Para.IsaretliMetin(h.IsaretliTutar), h.Aciklama ?? string.Empty))
            .ToList();
        _gorunum.PopulateColumns();
        foreach (DevExpress.XtraGrid.Columns.GridColumn sutun in _gorunum.Columns)
        {
            sutun.Caption = sutun.FieldName switch { "Saat" => "Saat", "Tur" => "İşlem", "Tutar" => "Tutar", _ => "Açıklama" };
            sutun.Width = sutun.FieldName switch { "Saat" => 60, "Tur" => 150, "Tutar" => 110, _ => 260 };
        }
        ParaSutunlari.Genislet(_gorunum, _gorunum.Columns["Saat"], "00:00 ");
        ParaSutunlari.Sigdir(_gorunum);
        _ozet.Text = $"Nakit satış {Para.Metin(oturum.NakitSatisToplami)}, kartlı toplam {Para.Metin(oturum.KartToplami)}, masraf {Para.Metin(oturum.MasrafToplami)}.";
        _beklenen.Text = $"Kasada olması gereken nakit: {Para.Metin(oturum.BeklenenNakit)}";
        _gunSonu.Enabled = gunSonuYetkisi;
        _sayilan.Enabled = _posGirildi.Enabled = _not.Enabled = gunSonuYetkisi;
        _gunSonuSonucu.Text = gunSonuYetkisi ? string.Empty : "Gün sonunu eczacı ya da muhasebeci yapar.";
        _gunSonuSonucu.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
        MesajGoster(string.Empty, DurumRengi.Bilgi);
    }

    private async Task KasaAcAsync(CancellationToken iptal)
    {
        try
        {
            var tutar = _acilisNakdi.Value;
            var oturum = await KilitliAsync(async () =>
            {
                await _servis.KasaAcAsync(tutar, _isler.Iptal);
                return await _servis.AcikKasaGetirAsync(_isler.Iptal);
            });
            if (!IsDisposed)
            {
                Goster(oturum);
                MesajGoster($"Kasa {Para.Metin(tutar)} ile açıldı.", DurumRengi.Uygun);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata) when (!iptal.IsCancellationRequested)
        {
            HatayiGoster(hata);
        }
    }

    private void HareketEkle(KasaHareketTuru tur)
    {
        var baslik = tur switch { KasaHareketTuru.Masraf => "Masraf ekle", KasaHareketTuru.ParaYatirma => "Kasaya para yatır", _ => "Kasadan para çek" };
        using var pencere = new TutarPenceresi(baslik, tur == KasaHareketTuru.Masraf ? "Açıklama (zorunlu)" : "Açıklama (isteğe bağlı)", tur == KasaHareketTuru.Masraf);
        if (pencere.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        var tutar = pencere.Tutar;
        var aciklama = pencere.Aciklama;
        _isler.Baslat(async iptal =>
        {
            try
            {
                var oturum = await KilitliAsync(async () =>
                {
                    switch (tur)
                    {
                        case KasaHareketTuru.Masraf:
                            await _servis.MasrafEkleAsync(tutar, aciklama!, _isler.Iptal);
                            break;
                        case KasaHareketTuru.ParaYatirma:
                            await _servis.ParaYatirAsync(tutar, aciklama, _isler.Iptal);
                            break;
                        default:
                            await _servis.ParaCekAsync(tutar, aciklama, _isler.Iptal);
                            break;
                    }
                    return await _servis.AcikKasaGetirAsync(_isler.Iptal);
                });
                if (!IsDisposed)
                {
                    Goster(oturum);
                    MesajGoster($"{tur.Ad()} {Para.Metin(tutar)} kaydedildi.", DurumRengi.Uygun);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception hata) when (!iptal.IsCancellationRequested)
            {
                HatayiGoster(hata);
            }
        }, "kasa-hareket");
    }

    private void GunSonuIstendi()
    {
        var sayilan = _sayilan.Value;
        decimal? pos = _posGirildi.Checked ? _pos.Value : null;
        var aciklama = string.IsNullOrWhiteSpace(_not.Text) ? null : _not.Text.Trim();
        if (!Ortak.OnayPenceresi.Sor(FindForm(), $"Gün sonu yapılsın mı? Saydığınız nakit {Para.Metin(sayilan)}. Kapatınca kasa kilitlenir.", "Günü kapat"))
        {
            return;
        }
        _isler.Baslat(async iptal =>
        {
            try
            {
                var ozet = await KilitliAsync(() => _servis.GunSonuYapAsync(sayilan, pos, aciklama, _isler.Iptal));
                if (IsDisposed)
                {
                    return;
                }
                _gunSonuSonucu.Text = $"{ozet.FarkMetni}\n{ozet.PosMetni}\nBeklenen nakit {Para.Metin(ozet.BeklenenNakit)}, sayılan {Para.Metin(ozet.SayilanNakit ?? 0)}.";
                var renk = ozet.FarkTuru == KasaFarkTuru.Yok ? DurumRengi.Uygun : DurumRengi.Uyari;
                _gunSonuSonucu.Appearance.ForeColor = _tema.DurumRenginiGetir(renk).Yazi;
                _gunSonu.Enabled = false;
                _masraf.Enabled = _paraYatir.Enabled = _paraCek.Enabled = false;
                MesajGoster("Gün sonu yapıldı, kasa kapandı. Satışa devam edilirse yeni kasa kendiliğinden açılır.", DurumRengi.Uygun);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception hata) when (!iptal.IsCancellationRequested)
            {
                HatayiGoster(hata);
            }
        }, "kasa-gunsonu");
    }

    private sealed record HareketSatiri(string Saat, string Tur, string Tutar, string Aciklama);
}
