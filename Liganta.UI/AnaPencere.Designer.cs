namespace Liganta.UI;

partial class AnaPencere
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
        anaKap = new DevExpress.XtraEditors.PanelControl();
        ustCubuk = new DevExpress.XtraEditors.HtmlContentControl();
        icerikAlani = new DevExpress.XtraEditors.PanelControl();
        menu = new Liganta.UI.Menu.KenarMenuDenetimi();
        ((System.ComponentModel.ISupportInitialize)anaKap).BeginInit();
        anaKap.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)ustCubuk).BeginInit();
        ((System.ComponentModel.ISupportInitialize)icerikAlani).BeginInit();
        SuspendLayout();
        anaKap.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        anaKap.Controls.Add(icerikAlani);
        anaKap.Controls.Add(ustCubuk);
        anaKap.Dock = System.Windows.Forms.DockStyle.Fill;
        anaKap.Location = new System.Drawing.Point(248, 0);
        anaKap.Name = "anaKap";
        anaKap.Size = new System.Drawing.Size(1032, 800);
        anaKap.TabIndex = 1;
        ustCubuk.AutoScroll = false;
        ustCubuk.Dock = System.Windows.Forms.DockStyle.Top;
        ustCubuk.Name = "ustCubuk";
        ustCubuk.Size = new System.Drawing.Size(1032, 72);
        ustCubuk.TabIndex = 1;
        ustCubuk.ElementMouseClick += UstCubukElemanTiklandi;
        icerikAlani.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        icerikAlani.Dock = System.Windows.Forms.DockStyle.Fill;
        icerikAlani.Name = "icerikAlani";
        icerikAlani.Size = new System.Drawing.Size(1032, 769);
        icerikAlani.TabIndex = 0;
        menu.Dock = System.Windows.Forms.DockStyle.Left;
        menu.Name = "menu";
        menu.Size = new System.Drawing.Size(248, 800);
        menu.TabIndex = 2;
        menu.OgeTiklandi += MenuOgesiTiklandi;
        menu.OturumuKapatTiklandi += OturumuKapatTiklandi;
        menu.KullaniciTiklandi += KullaniciTiklandi;
        AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        ClientSize = new System.Drawing.Size(1280, 800);
        Controls.Add(anaKap);
        Controls.Add(menu);
        Name = "AnaPencere";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        Text = "Liganta";
        WindowState = System.Windows.Forms.FormWindowState.Maximized;
        ((System.ComponentModel.ISupportInitialize)anaKap).EndInit();
        anaKap.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)ustCubuk).EndInit();
        ((System.ComponentModel.ISupportInitialize)icerikAlani).EndInit();
        ResumeLayout(false);
    }

    private DevExpress.XtraEditors.PanelControl anaKap;
    private DevExpress.XtraEditors.HtmlContentControl ustCubuk;
    private DevExpress.XtraEditors.PanelControl icerikAlani;
    private Liganta.UI.Menu.KenarMenuDenetimi menu;
}
