namespace Liganta.Tests.PostgreSql;

[CollectionDefinition(Ad)]
public sealed class PostgreSqlKoleksiyonu : ICollectionFixture<PostgreSqlVeritabani>
{
    public const string Ad = "PostgreSql";
}
