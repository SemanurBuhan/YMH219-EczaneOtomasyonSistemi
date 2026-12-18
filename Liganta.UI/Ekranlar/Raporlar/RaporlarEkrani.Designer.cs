namespace Liganta.UI.Ekranlar.Raporlar;

partial class RaporlarEkrani
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        baslikPaneli = new DevExpress.XtraEditors.PanelControl();
        baslikEtiketi = new DevExpress.XtraEditors.LabelControl();
        altBaslikEtiketi = new DevExpress.XtraEditors.LabelControl();
        listePaneli = new DevExpress.XtraEditors.PanelControl();
        raporListesi = new DevExpress.XtraEditors.ListBoxControl();
        grupEtiketi = new DevExpress.XtraEditors.LabelControl();
        raporAlani = new DevExpress.XtraEditors.PanelControl();
        ((System.ComponentModel.ISupportInitialize)baslikPaneli).BeginInit();
        baslikPaneli.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)listePaneli).BeginInit();
        listePaneli.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)raporListesi).BeginInit();
        ((System.ComponentModel.ISupportInitialize)raporAlani).BeginInit();
        SuspendLayout();
        baslikPaneli.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        baslikPaneli.Controls.Add(altBaslikEtiketi);
        baslikPaneli.Controls.Add(baslikEtiketi);
        baslikPaneli.Dock = System.Windows.Forms.DockStyle.Top;
        baslikPaneli.Name = "baslikPaneli";
        baslikPaneli.Padding = new System.Windows.Forms.Padding(32, 24, 32, 8);
        baslikPaneli.Size = new System.Drawing.Size(1000, 100);
        baslikPaneli.TabIndex = 0;
        baslikEtiketi.Appearance.Font = new System.Drawing.Font("Segoe UI Variable Display", 18F, System.Drawing.FontStyle.Bold);
        baslikEtiketi.Appearance.Options.UseFont = true;
        baslikEtiketi.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        baslikEtiketi.Dock = System.Windows.Forms.DockStyle.Top;
        baslikEtiketi.Name = "baslikEtiketi";
        baslikEtiketi.Size = new System.Drawing.Size(936, 36);
        baslikEtiketi.TabIndex = 0;
        baslikEtiketi.Text = "Raporlar";
        altBaslikEtiketi.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        altBaslikEtiketi.Dock = System.Windows.Forms.DockStyle.Fill;
        altBaslikEtiketi.Name = "altBaslikEtiketi";
        altBaslikEtiketi.TabIndex = 1;
        altBaslikEtiketi.Text = "Soldan bir rapor seçin.";
        listePaneli.Controls.Add(raporListesi);
        listePaneli.Controls.Add(grupEtiketi);
        listePaneli.Dock = System.Windows.Forms.DockStyle.Left;
        listePaneli.Name = "listePaneli";
        listePaneli.Padding = new System.Windows.Forms.Padding(12);
        listePaneli.Size = new System.Drawing.Size(300, 600);
        listePaneli.TabIndex = 1;
        grupEtiketi.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        grupEtiketi.Dock = System.Windows.Forms.DockStyle.Top;
        grupEtiketi.Name = "grupEtiketi";
        grupEtiketi.Padding = new System.Windows.Forms.Padding(8, 0, 0, 0);
        grupEtiketi.Size = new System.Drawing.Size(274, 28);
        grupEtiketi.TabIndex = 1;
        raporListesi.Dock = System.Windows.Forms.DockStyle.Fill;
        raporListesi.ItemHeight = 40;
        raporListesi.Name = "raporListesi";
        raporListesi.TabIndex = 0;
        raporListesi.SelectedIndexChanged += RaporSecildi;
        raporAlani.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        raporAlani.Dock = System.Windows.Forms.DockStyle.Fill;
        raporAlani.Name = "raporAlani";
        raporAlani.TabIndex = 2;
        Controls.Add(raporAlani);
        Controls.Add(listePaneli);
        Controls.Add(baslikPaneli);
        Name = "RaporlarEkrani";
        Size = new System.Drawing.Size(1000, 700);
        ((System.ComponentModel.ISupportInitialize)baslikPaneli).EndInit();
        baslikPaneli.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)raporListesi).EndInit();
        ((System.ComponentModel.ISupportInitialize)listePaneli).EndInit();
        listePaneli.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)raporAlani).EndInit();
        ResumeLayout(false);
    }

    private DevExpress.XtraEditors.PanelControl baslikPaneli;
    private DevExpress.XtraEditors.LabelControl baslikEtiketi;
    private DevExpress.XtraEditors.LabelControl altBaslikEtiketi;
    private DevExpress.XtraEditors.PanelControl listePaneli;
    private DevExpress.XtraEditors.ListBoxControl raporListesi;
    private DevExpress.XtraEditors.LabelControl grupEtiketi;
    private DevExpress.XtraEditors.PanelControl raporAlani;
}
