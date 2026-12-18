namespace Liganta.UI.Ekranlar.Ayarlar;

partial class AyarlarEkrani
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
        bolumListesi = new DevExpress.XtraEditors.ListBoxControl();
        bolumAlani = new DevExpress.XtraEditors.PanelControl();
        ((System.ComponentModel.ISupportInitialize)baslikPaneli).BeginInit();
        baslikPaneli.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)listePaneli).BeginInit();
        listePaneli.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)bolumListesi).BeginInit();
        ((System.ComponentModel.ISupportInitialize)bolumAlani).BeginInit();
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
        baslikEtiketi.Text = "Ayarlar";
        altBaslikEtiketi.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        altBaslikEtiketi.Dock = System.Windows.Forms.DockStyle.Fill;
        altBaslikEtiketi.Name = "altBaslikEtiketi";
        altBaslikEtiketi.TabIndex = 1;
        altBaslikEtiketi.Text = "Kullanıcıları, görünümü ve demo ayarlarını buradan yönetirsiniz.";
        listePaneli.Controls.Add(bolumListesi);
        listePaneli.Dock = System.Windows.Forms.DockStyle.Left;
        listePaneli.Name = "listePaneli";
        listePaneli.Padding = new System.Windows.Forms.Padding(12);
        listePaneli.Size = new System.Drawing.Size(264, 600);
        listePaneli.TabIndex = 1;
        bolumListesi.Dock = System.Windows.Forms.DockStyle.Fill;
        bolumListesi.ItemHeight = 40;
        bolumListesi.Name = "bolumListesi";
        bolumListesi.TabIndex = 0;
        bolumListesi.SelectedIndexChanged += BolumSecildi;
        bolumAlani.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        bolumAlani.Dock = System.Windows.Forms.DockStyle.Fill;
        bolumAlani.Padding = new System.Windows.Forms.Padding(8, 12, 32, 12);
        bolumAlani.Name = "bolumAlani";
        bolumAlani.TabIndex = 2;
        Controls.Add(bolumAlani);
        Controls.Add(listePaneli);
        Controls.Add(baslikPaneli);
        Name = "AyarlarEkrani";
        Size = new System.Drawing.Size(1000, 700);
        ((System.ComponentModel.ISupportInitialize)baslikPaneli).EndInit();
        baslikPaneli.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)bolumListesi).EndInit();
        ((System.ComponentModel.ISupportInitialize)listePaneli).EndInit();
        listePaneli.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)bolumAlani).EndInit();
        ResumeLayout(false);
    }

    private DevExpress.XtraEditors.PanelControl baslikPaneli;
    private DevExpress.XtraEditors.LabelControl baslikEtiketi;
    private DevExpress.XtraEditors.LabelControl altBaslikEtiketi;
    private DevExpress.XtraEditors.PanelControl listePaneli;
    private DevExpress.XtraEditors.ListBoxControl bolumListesi;
    private DevExpress.XtraEditors.PanelControl bolumAlani;
}
