namespace Liganta.Core.Asistan;

public sealed record SohbetMesaji(bool KullaniciMi, string Metin);

public sealed class AsistanSohbeti
{
    public const int EnFazlaMesaj = 8;

    public const int EnFazlaMesajUzunlugu = 600;

    private readonly List<SohbetMesaji> _mesajlar = [];
    private readonly Lock _kilit = new();

    public IReadOnlyList<SohbetMesaji> Mesajlar
    {
        get
        {
            lock (_kilit)
            {
                return _mesajlar.ToList().AsReadOnly();
            }
        }
    }

    public void Ekle(bool kullaniciMi, string metin)
    {
        if (string.IsNullOrWhiteSpace(metin))
        {
            return;
        }
        var kisa = metin.Trim();
        if (kisa.Length > EnFazlaMesajUzunlugu)
        {
            kisa = kisa[..EnFazlaMesajUzunlugu] + "…";
        }
        lock (_kilit)
        {
            _mesajlar.Add(new SohbetMesaji(kullaniciMi, kisa));
            while (_mesajlar.Count > EnFazlaMesaj)
            {
                _mesajlar.RemoveAt(0);
            }
        }
    }

    public void Temizle()
    {
        lock (_kilit)
        {
            _mesajlar.Clear();
        }
    }
}
