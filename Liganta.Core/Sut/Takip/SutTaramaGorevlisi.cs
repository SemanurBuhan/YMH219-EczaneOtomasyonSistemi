using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;

namespace Liganta.Core.Sut.Takip;

public sealed class SutTaramaGorevlisi
{
    public static readonly TimeSpan VarsayilanAralik = TimeSpan.FromHours(12);

    private readonly IYetkiDenetleyici _yetki;
    private readonly Func<CancellationToken, Task> _tara;
    private readonly TimeProvider _saat;
    private readonly Action<string, Exception> _gunluk;
    private readonly TimeSpan _aralik;

    public SutTaramaGorevlisi(IYetkiDenetleyici yetki, Func<CancellationToken, Task> tara, TimeProvider saat, Action<string, Exception> gunluk, TimeSpan? aralik = null)
    {
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(tara);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(gunluk);
        _yetki = yetki;
        _tara = tara;
        _saat = saat;
        _gunluk = gunluk;
        _aralik = aralik ?? VarsayilanAralik;
        if (_aralik <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(aralik), _aralik, "Aralık sıfırdan büyük olmalıdır.");
        }
    }

    public async Task CalistirAsync(CancellationToken iptal)
    {
        if (!_yetki.YetkisiVarMi(Yetki.SutTakibi))
        {
            return;
        }
        using var zamanlayici = new PeriodicTimer(_aralik, _saat);
        try
        {
            do
            {
                await BirKezCalistirAsync(iptal);
            }
            while (await zamanlayici.WaitForNextTickAsync(iptal));
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
        }
    }

    private async Task BirKezCalistirAsync(CancellationToken iptal)
    {
        try
        {
            await _tara(iptal);
        }
        catch (Exception hata) when (!iptal.IsCancellationRequested)
        {
            _gunluk("SUT duyuru taraması", hata);
        }
    }
}
