namespace Liganta.UI.Ekranlar.SiparisVeAlim;

partial class SiparisVeAlimEkrani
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
        sekmeler = new DevExpress.XtraTab.XtraTabControl();
        sekmeMalKabul = new DevExpress.XtraTab.XtraTabPage();
        ((System.ComponentModel.ISupportInitialize)baslikPaneli).BeginInit();
        baslikPaneli.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)sekmeler).BeginInit();
        sekmeler.SuspendLayout();
        SuspendLayout();
        baslikPaneli.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        baslikPaneli.Controls.Add(altBaslikEtiketi);
        baslikPaneli.Controls.Add(baslikEtiketi);
        baslikPaneli.Dock = System.Windows.Forms.DockStyle.Top;
        baslikPaneli.Name = "baslikPaneli";
        baslikPaneli.Padding = new System.Windows.Forms.Padding(32, 24, 32, 8);
        baslikPaneli.Size = new System.Drawing.Size(1000, 96);
        baslikPaneli.TabIndex = 0;
        baslikEtiketi.Appearance.Font = new System.Drawing.Font("Segoe UI Variable Display", 19.5F, System.Drawing.FontStyle.Bold);
        baslikEtiketi.Appearance.Options.UseFont = true;
        baslikEtiketi.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        baslikEtiketi.Dock = System.Windows.Forms.DockStyle.Top;
        baslikEtiketi.Name = "baslikEtiketi";
        baslikEtiketi.Size = new System.Drawing.Size(936, 38);
        baslikEtiketi.TabIndex = 0;
        baslikEtiketi.Text = "Sipariş ve alım";
        altBaslikEtiketi.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        altBaslikEtiketi.Dock = System.Windows.Forms.DockStyle.Fill;
        altBaslikEtiketi.Name = "altBaslikEtiketi";
        altBaslikEtiketi.TabIndex = 1;
        altBaslikEtiketi.Text = "Gelen kutuları karekodlarıyla okutup stoğa işleyin.";
        sekmeler.Dock = System.Windows.Forms.DockStyle.Fill;
        sekmeler.Name = "sekmeler";
        sekmeler.SelectedTabPage = sekmeMalKabul;
        sekmeler.Size = new System.Drawing.Size(1000, 600);
        sekmeler.TabIndex = 1;
        sekmeler.TabPages.AddRange(new DevExpress.XtraTab.XtraTabPage[] { sekmeMalKabul });
        sekmeMalKabul.Name = "sekmeMalKabul";
        sekmeMalKabul.Size = new System.Drawing.Size(998, 570);
        sekmeMalKabul.Text = "Mal kabul";
        Controls.Add(sekmeler);
        Controls.Add(baslikPaneli);
        Name = "SiparisVeAlimEkrani";
        Size = new System.Drawing.Size(1000, 700);
        ((System.ComponentModel.ISupportInitialize)baslikPaneli).EndInit();
        baslikPaneli.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)sekmeler).EndInit();
        sekmeler.ResumeLayout(false);
        ResumeLayout(false);
    }

    private DevExpress.XtraEditors.PanelControl baslikPaneli;
    private DevExpress.XtraEditors.LabelControl baslikEtiketi;
    private DevExpress.XtraEditors.LabelControl altBaslikEtiketi;
    private DevExpress.XtraTab.XtraTabControl sekmeler;
    private DevExpress.XtraTab.XtraTabPage sekmeMalKabul;
}
