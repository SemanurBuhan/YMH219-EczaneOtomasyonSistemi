using System.Runtime.InteropServices;

namespace Liganta.UI.Pencere;

public sealed class PencereCercevesi : NativeWindow
{
    public const int BaslikYuksekligi = 32;
    private const int UstKenarBandi = 6;

    private readonly Form _form;
    private readonly Control _dugmeKabi;
    private readonly BaslikDugmeleri _dugmeler;
    private readonly List<GecirgenAlan> _gecirgenler = [];
    private int _ustunde;
    private int _basili;
    private bool _etkin = true;
    private bool _karanlik;

    public PencereCercevesi(Form form, Control dugmeKabi)
    {
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(dugmeKabi);
        _form = form;
        _dugmeKabi = dugmeKabi;
        if (form is DevExpress.XtraEditors.XtraForm xtra)
        {
            xtra.AllowFormSkin = false;
        }
        _dugmeler = new BaslikDugmeleri(form) { Anchor = AnchorStyles.Top | AnchorStyles.Right };
        dugmeKabi.Controls.Add(_dugmeler);
        _dugmeler.BringToFront();
        dugmeKabi.SizeChanged += (_, _) => DugmeleriYerlestir();
        form.HandleCreated += (_, _) => Baglan();
        form.HandleDestroyed += (_, _) => ReleaseHandle();
        form.Activated += (_, _) => EtkinligiAyarla(true);
        form.Deactivate += (_, _) => EtkinligiAyarla(false);
        form.Resize += (_, _) => _dugmeler.Invalidate();
        form.DpiChanged += (_, _) => DugmeleriYerlestir();
        DugmeleriYerlestir();
        if (form.IsHandleCreated)
        {
            Baglan();
        }
    }

    public int BaslikPikseli => Ol(BaslikYuksekligi);

    private bool Boyutlanir => _form.FormBorderStyle is FormBorderStyle.Sizable or FormBorderStyle.SizableToolWindow;

    public void RenkleriAyarla(Color zemin, Color yazi, bool karanlik)
    {
        _dugmeler.RenkleriAyarla(zemin, yazi);
        _karanlik = karanlik;
        if (Handle != IntPtr.Zero)
        {
            Yerel.DwmAyarla(Handle, _karanlik);
        }
    }

    public void IstemciYuksekliginiAyarla(int yukseklik) => _form.Height += yukseklik - _form.ClientSize.Height;

    public void GecirgenYap(Control alan, Func<Point, bool>? etkilesimliMi = null)
    {
        ArgumentNullException.ThrowIfNull(alan);
        _gecirgenler.Add(new GecirgenAlan(this, alan, etkilesimliMi));
    }

    internal bool BaslikSeridinde(Point ekranNoktasi)
    {
        if (!_form.IsHandleCreated)
        {
            return false;
        }
        var nokta = _form.PointToClient(ekranNoktasi);
        return nokta.Y >= 0 && nokta.Y < BaslikPikseli && nokta.X >= 0 && nokta.X < _form.ClientSize.Width;
    }

    private int Ol(int piksel) => (int)Math.Round(piksel * _form.DeviceDpi / 96f);

    private void DugmeleriYerlestir()
    {
        _dugmeler.BoyutuAyarla(BaslikPikseli);
        _dugmeler.Location = new Point(_dugmeKabi.ClientSize.Width - _dugmeler.Width, 0);
    }

    private void EtkinligiAyarla(bool etkin)
    {
        _etkin = etkin;
        _dugmeler.DurumuAyarla(_ustunde, _basili, _etkin);
    }

    private void Baglan()
    {
        if (Handle == _form.Handle)
        {
            return;
        }
        var istemci = _form.ClientSize;
        AssignHandle(_form.Handle);
        Yerel.DwmAyarla(Handle, _karanlik);
        Yerel.CerceveyiYenile(Handle);
        if (_form.WindowState == FormWindowState.Normal)
        {
            var fark = new Size(_form.ClientSize.Width - istemci.Width, _form.ClientSize.Height - istemci.Height);
            if (fark != Size.Empty)
            {
                _form.Size -= fark;
            }
        }
        DugmeleriYerlestir();
    }

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case Yerel.WmNcCalcSize when m.WParam != IntPtr.Zero:
                IstemciAlaniniHesapla(m.LParam);
                m.Result = IntPtr.Zero;
                return;
            case Yerel.WmNcHitTest:
                m.Result = new IntPtr(Isabet(Yerel.EkranNoktasi(m.LParam), m));
                return;
            case Yerel.WmNcPaint:
                m.Result = Boyutlanir ? Varsayilan(m) : IntPtr.Zero;
                return;
            case Yerel.WmNcActivate:
                m.Result = Yerel.DefWindowProc(Handle, m.Msg, m.WParam, new IntPtr(-1));
                return;
            case Yerel.WmNcUahDrawCaption or Yerel.WmNcUahDrawFrame:
                m.Result = IntPtr.Zero;
                return;
            case Yerel.WmSetText or Yerel.WmSetIcon:
                var ileti = m;
                Yerel.GorunmezkenCalistir(Handle, () => base.WndProc(ref ileti));
                m.Result = ileti.Result;
                return;
            case Yerel.WmNcMouseMove:
                Ustunde((int)m.WParam);
                Yerel.FareAyrilinceHaberVer(Handle);
                m.Result = Varsayilan(m);
                return;
            case Yerel.WmNcMouseLeave:
                _basili = 0;
                Ustunde(0);
                m.Result = Varsayilan(m);
                return;
            case Yerel.WmNcLButtonDown when DugmeMi((int)m.WParam):
                _basili = (int)m.WParam;
                Ustunde(_basili);
                m.Result = IntPtr.Zero;
                return;
            case Yerel.WmNcLButtonUp when DugmeMi((int)m.WParam):
                var kod = (int)m.WParam;
                var basili = _basili;
                _basili = 0;
                Ustunde(kod);
                m.Result = IntPtr.Zero;
                if (basili == kod)
                {
                    DugmeyeBasildi(kod);
                }
                return;
            case Yerel.WmNcLButtonDblClk when DugmeMi((int)m.WParam):
                m.Result = IntPtr.Zero;
                return;
            case Yerel.WmNcLButtonDown or Yerel.WmNcLButtonUp or Yerel.WmNcLButtonDblClk:
                m.Result = Varsayilan(m);
                return;
        }
        base.WndProc(ref m);
    }

    private IntPtr Varsayilan(Message m) => Yerel.DefWindowProc(Handle, m.Msg, m.WParam, m.LParam);

    private static bool DugmeMi(int kod) => kod is Yerel.HtMinButton or Yerel.HtMaxButton or Yerel.HtClose;

    private void Ustunde(int kod)
    {
        _ustunde = DugmeMi(kod) ? kod : 0;
        if (_ustunde == 0)
        {
            _basili = 0;
        }
        _dugmeler.DurumuAyarla(_ustunde, _basili, _etkin);
    }

    private void DugmeyeBasildi(int kod)
    {
        switch (kod)
        {
            case Yerel.HtClose:
                _form.Close();
                break;
            case Yerel.HtMaxButton:
                _form.WindowState = _form.WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
                break;
            case Yerel.HtMinButton:
                _form.WindowState = FormWindowState.Minimized;
                break;
        }
    }

    private void IstemciAlaniniHesapla(IntPtr parametreler)
    {
        var alan = Marshal.PtrToStructure<Yerel.Dikdortgen>(parametreler);
        var (yatay, dikey) = Yerel.KenarKalinligi(Handle);
        if (Yerel.IsZoomed(Handle))
        {
            alan.Sol += yatay;
            alan.Sag -= yatay;
            alan.Ust += dikey;
            alan.Alt -= dikey;
        }
        else if (Boyutlanir)
        {
            alan.Sol += yatay;
            alan.Sag -= yatay;
            alan.Alt -= dikey;
        }
        Marshal.StructureToPtr(alan, parametreler, false);
    }

    private int Isabet(Point ekranNoktasi, Message m)
    {
        var dugme = _dugmeler.KodBul(ekranNoktasi);
        if (dugme != 0)
        {
            return dugme;
        }
        var nokta = _form.PointToClient(ekranNoktasi);
        var istemci = _form.ClientSize;
        var icinde = nokta.X >= 0 && nokta.X < istemci.Width && nokta.Y >= 0 && nokta.Y < istemci.Height;
        if (!icinde)
        {
            return (int)Varsayilan(m);
        }
        if (Boyutlanir && _form.WindowState == FormWindowState.Normal)
        {
            var bant = Ol(UstKenarBandi);
            if (nokta.Y < bant)
            {
                return nokta.X < bant * 2 ? Yerel.HtTopLeft : nokta.X >= istemci.Width - bant * 2 ? Yerel.HtTopRight : Yerel.HtTop;
            }
        }
        return nokta.Y < BaslikPikseli ? Yerel.HtCaption : Yerel.HtClient;
    }

    private sealed class GecirgenAlan : NativeWindow
    {
        private readonly PencereCercevesi _cerceve;
        private readonly Control _alan;
        private readonly Func<Point, bool>? _etkilesimliMi;

        public GecirgenAlan(PencereCercevesi cerceve, Control alan, Func<Point, bool>? etkilesimliMi)
        {
            _cerceve = cerceve;
            _alan = alan;
            _etkilesimliMi = etkilesimliMi;
            alan.HandleCreated += (_, _) => AssignHandle(alan.Handle);
            alan.HandleDestroyed += (_, _) => ReleaseHandle();
            if (alan.IsHandleCreated)
            {
                AssignHandle(alan.Handle);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Yerel.WmNcHitTest)
            {
                var ekran = Yerel.EkranNoktasi(m.LParam);
                if (_cerceve.BaslikSeridinde(ekran) && !(_etkilesimliMi?.Invoke(_alan.PointToClient(ekran)) ?? false))
                {
                    m.Result = new IntPtr(Yerel.HtTransparent);
                    return;
                }
            }
            base.WndProc(ref m);
        }
    }
}
