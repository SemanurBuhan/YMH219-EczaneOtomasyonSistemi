using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Liganta.Data.YerelSunucu;

public static class SurecBulucu
{
    private const uint SinirliBilgi = 0x1000;

    private const int EnUzunYol = 32768;

    public static string? DosyaYolu(int islemNo) =>
        OperatingSystem.IsWindows() ? WindowsDosyaYolu(islemNo) : GenelDosyaYolu(islemNo);

    private static string? GenelDosyaYolu(int islemNo)
    {
        try
        {
            using var islem = Process.GetProcessById(islemNo);
            return islem.MainModule?.FileName;
        }
        catch (Exception hata) when (hata is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }

    private static string? WindowsDosyaYolu(int islemNo)
    {
        var tutamac = OpenProcess(SinirliBilgi, false, islemNo);
        if (tutamac == IntPtr.Zero)
        {
            return null;
        }
        try
        {
            var yol = new StringBuilder(EnUzunYol);
            var uzunluk = yol.Capacity;
            return QueryFullProcessImageName(tutamac, 0, yol, ref uzunluk) ? yol.ToString() : null;
        }
        finally
        {
            CloseHandle(tutamac);
        }
    }

    public static bool ProgramMi(int islemNo, string dosya) =>
        string.Equals(DosyaYolu(islemNo), Path.GetFullPath(dosya), StringComparison.OrdinalIgnoreCase);

    public static int Sonlandir(string dosya)
    {
        var sayi = 0;
        foreach (var islem in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(dosya)))
        {
            using (islem)
            {
                if (!ProgramMi(islem.Id, dosya))
                {
                    continue;
                }
                try
                {
                    islem.Kill();
                    islem.WaitForExit(5000);
                    sayi++;
                }
                catch (Exception hata) when (hata is InvalidOperationException or Win32Exception)
                {
                }
            }
        }
        return sayi;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint erisim, [MarshalAs(UnmanagedType.Bool)] bool devral, int islemNo);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr tutamac);

    [DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryFullProcessImageName(IntPtr tutamac, uint bicim, StringBuilder yol, ref int uzunluk);
}
