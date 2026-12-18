using Liganta.Core.Zaman;
using System.Diagnostics;
using DevExpress.Drawing.Printing;
using DevExpress.Export;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrintingLinks;

namespace Liganta.UI.Ortak;

public static class ListeDisaAktarici
{
    public static string DosyaAdiOlustur(string ekranAdi, DateTime tarih, DisaAktarmaBicimi bicim)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ekranAdi);
        var gecersiz = Path.GetInvalidFileNameChars();
        var temiz = new string(ekranAdi.Trim().Select(k => gecersiz.Contains(k) ? '-' : k).ToArray());
        return $"{temiz} {tarih:yyyy-MM-dd}{Uzanti(bicim)}";
    }

    public static string Uzanti(DisaAktarmaBicimi bicim) => bicim == DisaAktarmaBicimi.Excel ? ".xlsx" : ".pdf";

    public static string? Aktar(GridControl tablo, string ekranAdi, DisaAktarmaBicimi bicim, IWin32Window? sahip)
    {
        ArgumentNullException.ThrowIfNull(tablo);
        if (tablo.MainView is null || tablo.MainView.DataRowCount == 0)
        {
            XtraMessageBox.Show(
                sahip,
                "Aktarılacak kayıt yok. Önce listeyi doldurun, sonra yeniden deneyin.",
                "Liganta",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return null;
        }

        using var diyalog = new SaveFileDialog
        {
            Title = bicim == DisaAktarmaBicimi.Excel ? "Excel dosyası olarak kaydet" : "PDF dosyası olarak kaydet",
            Filter = bicim == DisaAktarmaBicimi.Excel ? "Excel çalışma kitabı (*.xlsx)|*.xlsx" : "PDF belgesi (*.pdf)|*.pdf",
            FileName = DosyaAdiOlustur(ekranAdi, TurkiyeSaati.SimdiYerel(TimeProvider.System), bicim),
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            OverwritePrompt = true,
            AddExtension = true,
            DefaultExt = Uzanti(bicim).TrimStart('.')
        };
        if (diyalog.ShowDialog(sahip) != DialogResult.OK)
        {
            return null;
        }

        try
        {
            DosyayaYaz(tablo, diyalog.FileName, bicim);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            XtraMessageBox.Show(
                sahip,
                $"Dosya yazılamadı. Aynı adlı dosya başka bir programda açıksa kapatın ya da başka bir klasör seçip yeniden deneyin. Ayrıntı: {hata.Message}",
                "Liganta",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return null;
        }

        DosyayiAcmayiSor(sahip, diyalog.FileName);
        return diyalog.FileName;
    }

    public static void DosyayaYaz(GridControl tablo, string yol, DisaAktarmaBicimi bicim)
    {
        ArgumentNullException.ThrowIfNull(tablo);
        ArgumentException.ThrowIfNullOrWhiteSpace(yol);
        if (bicim == DisaAktarmaBicimi.Excel)
        {
            ExcelYaz(tablo, yol);
        }
        else
        {
            PdfYaz(tablo, yol);
        }
    }

    private static void ExcelYaz(GridControl tablo, string yol)
    {
        var secenek = new XlsxExportOptionsEx { ExportType = ExportType.WYSIWYG };
        tablo.ExportToXlsx(yol, secenek);
    }

    private static void PdfYaz(GridControl tablo, string yol)
    {
        using var sistem = new PrintingSystem();
        using var baglanti = new PrintableComponentLink(sistem)
        {
            Component = tablo,
            Landscape = true,
            PaperKind = DXPaperKind.A4,
            Margins = new System.Drawing.Printing.Margins(40, 40, 40, 40)
        };
        baglanti.CreateDocument();
        baglanti.PrintingSystem.ExportToPdf(yol);
    }

    private static void DosyayiAcmayiSor(IWin32Window? sahip, string yol)
    {
        var secenekler = new XtraMessageBoxArgs
        {
            Owner = sahip as Form,
            Caption = "Liganta",
            Text = $"Dosya kaydedildi: {yol}",
            Buttons = [DialogResult.Yes, DialogResult.No],
            Icon = SystemIcons.Information
        };
        secenekler.Showing += (_, e) =>
        {
            e.Buttons[DialogResult.Yes].Text = "Dosyayı aç";
            e.Buttons[DialogResult.No].Text = "Kapat";
        };
        if (XtraMessageBox.Show(secenekler) == DialogResult.Yes)
        {
            Process.Start(new ProcessStartInfo(yol) { UseShellExecute = true });
        }
    }
}
