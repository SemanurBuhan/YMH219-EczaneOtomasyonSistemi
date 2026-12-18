namespace Liganta.UI.Ekranlar.Ayarlar;

partial class GorunumBolumu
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
        baslikEtiketi = new DevExpress.XtraEditors.LabelControl();
        altBaslikEtiketi = new DevExpress.XtraEditors.LabelControl();
        aydinlikDugmesi = new DevExpress.XtraEditors.CheckButton();
        karanlikDugmesi = new DevExpress.XtraEditors.CheckButton();
        sistemDugmesi = new DevExpress.XtraEditors.CheckButton();
        notEtiketi = new DevExpress.XtraEditors.LabelControl();
        SuspendLayout();
        baslikEtiketi.Appearance.Font = new System.Drawing.Font("Segoe UI Variable Display", 13.5F, System.Drawing.FontStyle.Bold);
        baslikEtiketi.Appearance.Options.UseFont = true;
        baslikEtiketi.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        baslikEtiketi.Location = new System.Drawing.Point(0, 0);
        baslikEtiketi.Name = "baslikEtiketi";
        baslikEtiketi.Size = new System.Drawing.Size(600, 30);
        baslikEtiketi.TabIndex = 0;
        baslikEtiketi.Text = "Görünüm";
        altBaslikEtiketi.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        altBaslikEtiketi.Location = new System.Drawing.Point(0, 32);
        altBaslikEtiketi.Name = "altBaslikEtiketi";
        altBaslikEtiketi.Size = new System.Drawing.Size(600, 24);
        altBaslikEtiketi.TabIndex = 1;
        altBaslikEtiketi.Text = "Aydınlık, karanlık ya da Windows'un seçimine uyan görünüm.";
        aydinlikDugmesi.GroupIndex = 1;
        aydinlikDugmesi.Location = new System.Drawing.Point(0, 76);
        aydinlikDugmesi.Name = "aydinlikDugmesi";
        aydinlikDugmesi.Size = new System.Drawing.Size(180, 72);
        aydinlikDugmesi.TabIndex = 2;
        aydinlikDugmesi.Text = "Aydınlık";
        aydinlikDugmesi.CheckedChanged += SecimDegisti;
        karanlikDugmesi.GroupIndex = 1;
        karanlikDugmesi.Location = new System.Drawing.Point(196, 76);
        karanlikDugmesi.Name = "karanlikDugmesi";
        karanlikDugmesi.Size = new System.Drawing.Size(180, 72);
        karanlikDugmesi.TabIndex = 3;
        karanlikDugmesi.Text = "Karanlık";
        karanlikDugmesi.CheckedChanged += SecimDegisti;
        sistemDugmesi.GroupIndex = 1;
        sistemDugmesi.Location = new System.Drawing.Point(392, 76);
        sistemDugmesi.Name = "sistemDugmesi";
        sistemDugmesi.Size = new System.Drawing.Size(180, 72);
        sistemDugmesi.TabIndex = 4;
        sistemDugmesi.Text = "Windows'a uy";
        sistemDugmesi.CheckedChanged += SecimDegisti;
        notEtiketi.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        notEtiketi.Location = new System.Drawing.Point(0, 164);
        notEtiketi.Name = "notEtiketi";
        notEtiketi.Size = new System.Drawing.Size(600, 24);
        notEtiketi.TabIndex = 5;
        notEtiketi.Text = "Kullanıcı başına saklanır. Üst çubuktaki ay simgesiyle de değiştirilebilir.";
        Controls.Add(notEtiketi);
        Controls.Add(sistemDugmesi);
        Controls.Add(karanlikDugmesi);
        Controls.Add(aydinlikDugmesi);
        Controls.Add(altBaslikEtiketi);
        Controls.Add(baslikEtiketi);
        Name = "GorunumBolumu";
        Size = new System.Drawing.Size(700, 300);
        ResumeLayout(false);
    }

    private DevExpress.XtraEditors.LabelControl baslikEtiketi;
    private DevExpress.XtraEditors.LabelControl altBaslikEtiketi;
    private DevExpress.XtraEditors.CheckButton aydinlikDugmesi;
    private DevExpress.XtraEditors.CheckButton karanlikDugmesi;
    private DevExpress.XtraEditors.CheckButton sistemDugmesi;
    private DevExpress.XtraEditors.LabelControl notEtiketi;
}
