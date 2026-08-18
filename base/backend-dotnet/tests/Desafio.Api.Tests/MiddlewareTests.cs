using Desafio.Api.Api.Middlewares;
using Desafio.Api.Dominio;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace Desafio.Api.Tests;

public class MiddlewareTests
{
    [Fact]
    public async Task Deve_transformar_excecao_de_dominio_em_resposta_json()
    {
        var middleware = new TratamentoDeErroMiddleware(
            _ => throw new ValidacaoException("Dados inválidos", [new DetalheErro("nome", "obrigatorio")]),
            NullLogger<TratamentoDeErroMiddleware>.Instance);
        var contexto = new DefaultHttpContext();
        contexto.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(contexto);

        Assert.Equal(StatusCodes.Status400BadRequest, contexto.Response.StatusCode);
        Assert.Equal("application/json; charset=utf-8", contexto.Response.ContentType);
        contexto.Response.Body.Position = 0;
        Assert.Contains("ValidacaoInvalida", await new StreamReader(contexto.Response.Body).ReadToEndAsync());
    }

    [Fact]
    public async Task Deve_transformar_excecao_desconhecida_em_500()
    {
        var middleware = new TratamentoDeErroMiddleware(
            _ => throw new InvalidOperationException("falha"),
            NullLogger<TratamentoDeErroMiddleware>.Instance);
        var contexto = new DefaultHttpContext();
        contexto.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(contexto);

        Assert.Equal(StatusCodes.Status500InternalServerError, contexto.Response.StatusCode);
        contexto.Response.Body.Position = 0;
        Assert.Contains("ErroInterno", await new StreamReader(contexto.Response.Body).ReadToEndAsync());
    }
}
