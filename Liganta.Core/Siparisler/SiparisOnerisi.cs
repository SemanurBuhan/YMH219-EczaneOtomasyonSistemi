namespace Liganta.Core.Siparisler;

public sealed class SiparisOnerisi
{
    public const int OrtalamaGunu = 30;

    public SiparisOnerisi(StokHizi hiz, int hedefGun)
    {
        ArgumentNullException.ThrowIfNull(hiz);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(hedefGun);
        Hiz = hiz;
        HedefGun = hedefGun;
        GunlukOrtalama = (decimal)Math.Max(0, hiz.SatilanAdet) / OrtalamaGunu;
        KacGunYeter = GunlukOrtalama == 0 ? null : (int)Math.Floor(Math.Max(0, hiz.Stok) / GunlukOrtalama);
        var hedefStok = Math.Max((int)Math.Ceiling(GunlukOrtalama * hedefGun), hiz.KritikSeviye);
        Miktar = Math.Max(0, hedefStok - Math.Max(0, hiz.Stok));
    }

    public StokHizi Hiz { get; }

    public int HedefGun { get; }

    public decimal GunlukOrtalama { get; }

    public int? KacGunYeter { get; }

    public int Miktar { get; }

    public bool SiparisGerekliMi => Miktar > 0;

    public string KacGunYeterMetni => KacGunYeter switch
    {
        null => "Hesaplanamıyor",
        0 when Hiz.Stok <= 0 => "Tükendi",
        0 => "Bugün bitebilir",
        { } gun => $"{gun} gün"
    };

    public string Neden
    {
        get
        {
            if (!SiparisGerekliMi)
            {
                return "Stok yeterli";
            }
            if (Hiz.Stok <= 0)
            {
                return GunlukOrtalama == 0 ? "Rafta yok, son 30 günde satılmadı" : "Rafta yok";
            }
            if (KacGunYeter is { } gun && gun < HedefGun)
            {
                return $"Stok {HedefGun} güne yetmiyor";
            }
            return "Kritik seviyenin altında";
        }
    }
}
