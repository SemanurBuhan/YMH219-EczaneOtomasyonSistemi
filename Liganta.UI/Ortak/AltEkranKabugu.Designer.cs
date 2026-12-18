namespace Liganta.UI.Ortak;

partial class AltEkranKabugu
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
        geriPaneli = new DevExpress.XtraEditors.PanelControl();
        geriDugmesi = new DevExpress.XtraEditors.SimpleButton();
        icerikPaneli = new DevExpress.XtraEditors.PanelControl();
        ((System.ComponentModel.ISupportInitialize)geriPaneli).BeginInit();
        geriPaneli.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)icerikPaneli).BeginInit();
        SuspendLayout();
        geriPaneli.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        geriPaneli.Controls.Add(geriDugmesi);
        geriPaneli.Dock = System.Windows.Forms.DockStyle.Top;
        geriPaneli.Name = "geriPaneli";
        geriPaneli.Padding = new System.Windows.Forms.Padding(32, 12, 32, 0);
        geriPaneli.Size = new System.Drawing.Size(1000, 52);
        geriPaneli.TabIndex = 0;
        geriDugmesi.Dock = System.Windows.Forms.DockStyle.Left;
        geriDugmesi.Name = "geriDugmesi";
        geriDugmesi.Size = new System.Drawing.Size(220, 40);
        geriDugmesi.TabIndex = 0;
        geriDugmesi.Text = "Geri";
        geriDugmesi.Click += GeriDugmesiTiklandi;
        icerikPaneli.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        icerikPaneli.Dock = System.Windows.Forms.DockStyle.Fill;
        icerikPaneli.Name = "icerikPaneli";
        icerikPaneli.TabIndex = 1;
        Controls.Add(icerikPaneli);
        Controls.Add(geriPaneli);
        Name = "AltEkranKabugu";
        Size = new System.Drawing.Size(1000, 700);
        geriPaneli.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)geriPaneli).EndInit();
        ((System.ComponentModel.ISupportInitialize)icerikPaneli).EndInit();
        ResumeLayout(false);
    }

    private DevExpress.XtraEditors.PanelControl geriPaneli;
    private DevExpress.XtraEditors.SimpleButton geriDugmesi;
    private DevExpress.XtraEditors.PanelControl icerikPaneli;
}
