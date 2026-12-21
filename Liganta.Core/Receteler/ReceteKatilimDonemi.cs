namespace Liganta.Core.Receteler;

public sealed record ReceteKatilimDonemi(DateOnly GecerlilikBaslangici, int SabitKutuSayisi, decimal SabitPay, decimal EkKutuBasinaPay, string Kaynak);
