namespace Liganta.UI.Ekranlar.AnaSayfa;

partial class IsSatiriKontrolu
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
        onemSeridi = new DevExpress.XtraEditors.PanelControl();
        baglantiEtiketi = new DevExpress.XtraEditors.LabelControl();
        icerikPaneli = new DevExpress.XtraEditors.PanelControl();
        baslikEtiketi = new DevExpress.XtraEditors.LabelControl();
        aciklamaEtiketi = new DevExpress.XtraEditors.LabelControl();
        ((System.ComponentModel.ISupportInitialize)onemSeridi).BeginInit();
        ((System.ComponentModel.ISupportInitialize)icerikPaneli).BeginInit();
        icerikPaneli.SuspendLayout();
        SuspendLayout();
        onemSeridi.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        onemSeridi.Dock = System.Windows.Forms.DockStyle.Left;
        onemSeridi.Name = "onemSeridi";
        onemSeridi.Size = new System.Drawing.Size(6, 80);
        onemSeridi.TabIndex = 0;
        baglantiEtiketi.Appearance.Font = new System.Drawing.Font("Segoe UI Variable Display", 10.5F, System.Drawing.FontStyle.Bold);
        baglantiEtiketi.Appearance.Options.UseFont = true;
        baglantiEtiketi.Appearance.Options.UseTextOptions = true;
        baglantiEtiketi.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        baglantiEtiketi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        baglantiEtiketi.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        baglantiEtiketi.Cursor = System.Windows.Forms.Cursors.Hand;
        baglantiEtiketi.Dock = System.Windows.Forms.DockStyle.Right;
        baglantiEtiketi.Name = "baglantiEtiketi";
        baglantiEtiketi.Size = new System.Drawing.Size(140, 80);
        baglantiEtiketi.TabIndex = 2;
        baglantiEtiketi.Text = "Listeyi aç";
        baglantiEtiketi.Click += BaglantiTiklandi;
        icerikPaneli.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        icerikPaneli.Controls.Add(aciklamaEtiketi);
        icerikPaneli.Controls.Add(baslikEtiketi);
        icerikPaneli.Dock = System.Windows.Forms.DockStyle.Fill;
        icerikPaneli.Name = "icerikPaneli";
        icerikPaneli.Padding = new System.Windows.Forms.Padding(16, 8, 8, 8);
        icerikPaneli.TabIndex = 1;
        baslikEtiketi.Appearance.Font = new System.Drawing.Font("Segoe UI Variable Display", 10.5F, System.Drawing.FontStyle.Bold);
        baslikEtiketi.Appearance.Options.UseFont = true;
        baslikEtiketi.Appearance.Options.UseTextOptions = true;
        baslikEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        baslikEtiketi.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        baslikEtiketi.Dock = System.Windows.Forms.DockStyle.Top;
        baslikEtiketi.Name = "baslikEtiketi";
        baslikEtiketi.Size = new System.Drawing.Size(400, 26);
        baslikEtiketi.TabIndex = 1;
        aciklamaEtiketi.Appearance.Options.UseTextOptions = true;
        aciklamaEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        aciklamaEtiketi.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        aciklamaEtiketi.Dock = System.Windows.Forms.DockStyle.Fill;
        aciklamaEtiketi.Name = "aciklamaEtiketi";
        aciklamaEtiketi.TabIndex = 0;
        Controls.Add(icerikPaneli);
        Controls.Add(baglantiEtiketi);
        Controls.Add(onemSeridi);
        Name = "IsSatiriKontrolu";
        Size = new System.Drawing.Size(700, 80);
        ((System.ComponentModel.ISupportInitialize)onemSeridi).EndInit();
        icerikPaneli.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)icerikPaneli).EndInit();
        ResumeLayout(false);
    }

    private DevExpress.XtraEditors.PanelControl onemSeridi;
    private DevExpress.XtraEditors.LabelControl baglantiEtiketi;
    private DevExpress.XtraEditors.PanelControl icerikPaneli;
    private DevExpress.XtraEditors.LabelControl baslikEtiketi;
    private DevExpress.XtraEditors.LabelControl aciklamaEtiketi;
}
