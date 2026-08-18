using Desafio.Api.Infraestrutura;

namespace Desafio.Api.Tests;

public class InfraestruturaTests
{
    [Fact]
    public void Fabrica_de_contexto_deve_criar_contexto_com_configuracao_padrao()
    {
        using var contexto = new AppDbContextFactory().CreateDbContext([]);

        Assert.NotNull(contexto.Database.ProviderName);
        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", contexto.Database.ProviderName);
    }
}
