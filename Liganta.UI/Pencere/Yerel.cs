using System.Runtime.InteropServices;

namespace Liganta.UI.Pencere;

internal static class Yerel
{
    public const int WmSetText = 0x000C;
    public const int WmSetIcon = 0x0080;
    public const int WmNcCalcSize = 0x0083;
    public const int WmNcHitTest = 0x0084;
    public const int WmNcPaint = 0x0085;
    public const int WmNcActivate = 0x0086;
    public const int WmNcMouseMove = 0x00A0;
    public const int WmNcLButtonDown = 0x00A1;
    public const int WmNcLButtonUp = 0x00A2;
    public const int WmNcLButtonDblClk = 0x00A3;
    public const int WmNcUahDrawCaption = 0x00AE;
    public const int WmNcUahDrawFrame = 0x00AF;
    public const int WmNcMouseLeave = 0x02A2;

    public const int HtTransparent = -1;
    public const int HtClient = 1;
    public const int HtCaption = 2;
    public const int HtMinButton = 8;
    public const int HtMaxButton = 9;
    public const int HtTop = 12;
    public const int HtTopLeft = 13;
    public const int HtTopRight = 14;
    public const int HtClose = 20;

    private const int GwlStyle = -16;
    private const long WsVisible = 0x10000000L;
    private const int SmCxSizeFrame = 32;
    private const int SmCySizeFrame = 33;
    private const int SmCxPaddedBorder = 92;
    private const uint SwpFrameChanged = 0x0020;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint TmeLeave = 0x2;
    private const uint TmeNonClient = 0x10;
    private const int DwmaNcRenderingPolicy = 2;
    private const int DwmaUseImmersiveDarkMode = 20;
    private const int DwmaWindowCornerPreference = 33;
    private const int WmSetRedraw = 0x000B;
    private const uint RdwInvalidate = 0x0001;
    private const uint RdwErase = 0x0004;
    private const uint RdwAllChildren = 0x0080;
    private const uint RdwUpdateNow = 0x0100;
    private const uint RdwFrame = 0x0400;

    [StructLayout(LayoutKind.Sequential)]
    public struct Dikdortgen
    {
        public int Sol;
        public int Ust;
        public int Sag;
        public int Alt;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FareIzleme
    {
        public uint Boyut;
        public uint Bayrak;
        public IntPtr Pencere;
        public uint Sure;
    }

    [DllImport("user32.dll", EntryPoint = "DefWindowProcW")]
    public static extern IntPtr DefWindowProc(IntPtr pencere, int mesaj, IntPtr w, IntPtr l);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetricsForDpi(int olcu, uint dpi);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr pencere);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsZoomed(IntPtr pencere);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr pencere, IntPtr sonra, int x, int y, int en, int boy, uint bayrak);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TrackMouseEvent(ref FareIzleme izleme);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr pencere, int sira);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr pencere, int sira, IntPtr deger);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr pencere, IntPtr bolge, [MarshalAs(UnmanagedType.Bool)] bool ciz);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendMessage(IntPtr pencere, int mesaj, IntPtr w, IntPtr l);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RedrawWindow(IntPtr pencere, IntPtr alan, IntPtr bolge, uint bayrak);

    public static void CizimiDurdur(IntPtr pencere) => SendMessage(pencere, WmSetRedraw, IntPtr.Zero, IntPtr.Zero);

    public static void CizimiSurdur(IntPtr pencere)
    {
        SendMessage(pencere, WmSetRedraw, new IntPtr(1), IntPtr.Zero);
        RedrawWindow(pencere, IntPtr.Zero, IntPtr.Zero, RdwInvalidate | RdwErase | RdwAllChildren | RdwUpdateNow | RdwFrame);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr pencere, int ozellik, ref int deger, int boyut);

    public static (int Yatay, int Dikey) KenarKalinligi(IntPtr pencere)
    {
        var dpi = GetDpiForWindow(pencere);
        if (dpi == 0)
        {
            dpi = 96;
        }
        var dolgu = GetSystemMetricsForDpi(SmCxPaddedBorder, dpi);
        return (GetSystemMetricsForDpi(SmCxSizeFrame, dpi) + dolgu, GetSystemMetricsForDpi(SmCySizeFrame, dpi) + dolgu);
    }

    public static void CerceveyiYenile(IntPtr pencere) =>
        SetWindowPos(pencere, IntPtr.Zero, 0, 0, 0, 0, SwpFrameChanged | SwpNoMove | SwpNoSize | SwpNoZOrder | SwpNoActivate);

    public static void FareAyrilinceHaberVer(IntPtr pencere)
    {
        var izleme = new FareIzleme
        {
            Boyut = (uint)Marshal.SizeOf<FareIzleme>(),
            Bayrak = TmeLeave | TmeNonClient,
            Pencere = pencere
        };
        TrackMouseEvent(ref izleme);
    }

    public static void GorunmezkenCalistir(IntPtr pencere, Action is_)
    {
        var bicem = GetWindowLongPtr(pencere, GwlStyle).ToInt64();
        var gorunur = (bicem & WsVisible) != 0;
        if (gorunur)
        {
            SetWindowLongPtr(pencere, GwlStyle, new IntPtr(bicem & ~WsVisible));
        }
        try
        {
            is_();
        }
        finally
        {
            if (gorunur)
            {
                SetWindowLongPtr(pencere, GwlStyle, new IntPtr(GetWindowLongPtr(pencere, GwlStyle).ToInt64() | WsVisible));
            }
        }
    }

    public static void DwmAyarla(IntPtr pencere, bool karanlik)
    {
        var acik = 2;
        DwmSetWindowAttribute(pencere, DwmaNcRenderingPolicy, ref acik, sizeof(int));
        var yuvarlak = 2;
        DwmSetWindowAttribute(pencere, DwmaWindowCornerPreference, ref yuvarlak, sizeof(int));
        var koyu = karanlik ? 1 : 0;
        DwmSetWindowAttribute(pencere, DwmaUseImmersiveDarkMode, ref koyu, sizeof(int));
        SetWindowRgn(pencere, IntPtr.Zero, true);
    }

    public static Point EkranNoktasi(IntPtr l)
    {
        var deger = l.ToInt64();
        return new Point((short)(deger & 0xFFFF), (short)((deger >> 16) & 0xFFFF));
    }
}
