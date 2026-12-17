namespace Liganta.UI.Ortak;

partial class DisaAktarmaCubugu
{
    private System.ComponentModel.IContainer components = null;

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        excelDugmesi = new DevExpress.XtraEditors.SimpleButton();
        pdfDugmesi = new DevExpress.XtraEditors.SimpleButton();
        SuspendLayout();
        excelDugmesi.Dock = System.Windows.Forms.DockStyle.Right;
        excelDugmesi.Name = "excelDugmesi";
        excelDugmesi.Size = new System.Drawing.Size(150, 36);
        excelDugmesi.TabIndex = 0;
        excelDugmesi.Text = "Excel'e aktar";
        excelDugmesi.Click += ExcelDugmesiTiklandi;
        pdfDugmesi.Dock = System.Windows.Forms.DockStyle.Right;
        pdfDugmesi.Name = "pdfDugmesi";
        pdfDugmesi.Size = new System.Drawing.Size(150, 36);
        pdfDugmesi.TabIndex = 1;
        pdfDugmesi.Text = "PDF'e aktar";
        pdfDugmesi.Click += PdfDugmesiTiklandi;
        AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        Controls.Add(excelDugmesi);
        Controls.Add(pdfDugmesi);
        Dock = System.Windows.Forms.DockStyle.Bottom;
        Name = "DisaAktarmaCubugu";
        Padding = new System.Windows.Forms.Padding(24, 6, 24, 6);
        Size = new System.Drawing.Size(900, 48);
        ResumeLayout(false);
    }

    private DevExpress.XtraEditors.SimpleButton excelDugmesi;
    private DevExpress.XtraEditors.SimpleButton pdfDugmesi;
}
