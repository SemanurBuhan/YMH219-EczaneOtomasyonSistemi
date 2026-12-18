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
        fluentFormDefaultManager = new DevExpress.XtraBars.FluentDesignSystem.FluentFormDefaultManager(components);
        fluentDesignFormControl = new DevExpress.XtraBars.FluentDesignSystem.FluentDesignFormControl();
        fluentDesignFormContainer = new DevExpress.XtraBars.FluentDesignSystem.FluentDesignFormContainer();
        ustCubuk = new DevExpress.XtraEditors.HtmlContentControl();
        icerikAlani = new DevExpress.XtraEditors.PanelControl();
        menu = new Liganta.UI.Menu.KenarMenuDenetimi();
        ((System.ComponentModel.ISupportInitialize)fluentFormDefaultManager).BeginInit();
        ((System.ComponentModel.ISupportInitialize)fluentDesignFormControl).BeginInit();
        fluentDesignFormContainer.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)ustCubuk).BeginInit();
        ((System.ComponentModel.ISupportInitialize)icerikAlani).BeginInit();
        SuspendLayout();
        fluentFormDefaultManager.Form = this;
        fluentDesignFormControl.FluentDesignForm = this;
        fluentDesignFormControl.Name = "fluentDesignFormControl";
        fluentDesignFormControl.Size = new System.Drawing.Size(1280, 31);
        fluentDesignFormControl.TabIndex = 0;
        fluentDesignFormControl.TabStop = false;
        fluentDesignFormContainer.Controls.Add(icerikAlani);
        fluentDesignFormContainer.Controls.Add(ustCubuk);
        fluentDesignFormContainer.Dock = System.Windows.Forms.DockStyle.Fill;
        fluentDesignFormContainer.Location = new System.Drawing.Point(248, 31);
        fluentDesignFormContainer.Name = "fluentDesignFormContainer";
        fluentDesignFormContainer.Size = new System.Drawing.Size(1032, 769);
        fluentDesignFormContainer.TabIndex = 1;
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
        menu.Size = new System.Drawing.Size(248, 769);
        menu.TabIndex = 2;
        menu.OgeTiklandi += MenuOgesiTiklandi;
        menu.OturumuKapatTiklandi += OturumuKapatTiklandi;
        menu.KullaniciTiklandi += KullaniciTiklandi;
        AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        ClientSize = new System.Drawing.Size(1280, 800);
        Controls.Add(fluentDesignFormContainer);
        Controls.Add(menu);
        Controls.Add(fluentDesignFormControl);
        FluentDesignFormControl = fluentDesignFormControl;
        Name = "AnaPencere";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        Text = "Liganta";
        WindowState = System.Windows.Forms.FormWindowState.Maximized;
        ((System.ComponentModel.ISupportInitialize)fluentFormDefaultManager).EndInit();
        ((System.ComponentModel.ISupportInitialize)fluentDesignFormControl).EndInit();
        fluentDesignFormContainer.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)ustCubuk).EndInit();
        ((System.ComponentModel.ISupportInitialize)icerikAlani).EndInit();
        ResumeLayout(false);
    }

    private DevExpress.XtraBars.FluentDesignSystem.FluentFormDefaultManager fluentFormDefaultManager;
    private DevExpress.XtraBars.FluentDesignSystem.FluentDesignFormControl fluentDesignFormControl;
    private DevExpress.XtraBars.FluentDesignSystem.FluentDesignFormContainer fluentDesignFormContainer;
    private DevExpress.XtraEditors.HtmlContentControl ustCubuk;
    private DevExpress.XtraEditors.PanelControl icerikAlani;
    private Liganta.UI.Menu.KenarMenuDenetimi menu;
}
