namespace Liganta.Tests.PostgreSql;

[CollectionDefinition(Ad)]
public sealed class PostgreSqlKoleksiyonu : ICollectionFixture<PostgreSqlVeritabani>
{
    public const string Ad = "PostgreSql";
}

[CollectionDefinition(Ad)]
public sealed class EkranKapanisiKoleksiyonu : ICollectionFixture<EkranKapanisiVeritabani>
{
    public const string Ad = "PostgreSql ekran kapanışı";
}

public sealed class EkranKapanisiVeritabani() : PostgreSqlVeritabani("_ekran");
