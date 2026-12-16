namespace Liganta.Core.Fiyatlar;

public sealed record FiyatUygulamaSonucu(int UygulananSayisi, IReadOnlyList<FiyatDegisikligi> Atlananlar);
