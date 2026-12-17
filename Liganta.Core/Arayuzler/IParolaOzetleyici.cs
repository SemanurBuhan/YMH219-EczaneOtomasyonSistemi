namespace Liganta.Core.Arayuzler;

public interface IParolaOzetleyici
{
    string Ozetle(string parola);

    bool Dogrula(string parola, string saklananOzet);
}
