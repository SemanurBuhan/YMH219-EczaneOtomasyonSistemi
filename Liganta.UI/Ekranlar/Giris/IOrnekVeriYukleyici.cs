namespace Liganta.UI.Ekranlar.Giris;

public interface IOrnekVeriYukleyici
{
    Task YukleAsync(CancellationToken iptal, IProgress<string>? ilerleme = null);
}
