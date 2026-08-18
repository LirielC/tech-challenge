using Desafio.Api.Api.Contratos;
using Desafio.Api.Dominio;
using Desafio.Api.Infraestrutura;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Desafio.Api.Aplicacao;

public class BeneficiarioServico(AppDbContext db)
{
    private const string CodigoViolacaoDeUnicidade = "23505";

    public async Task<EnvelopePaginado<BeneficiarioResponse>> ListarAsync(
        int pagina,
        int tamanho,
        StatusBeneficiario? status,
        Guid? planoId,
        CancellationToken cancellationToken)
    {
        if (pagina < 1)
        {
            throw new ValidacaoException("Parâmetros de paginação inválidos", [new DetalheErro("pagina", "invalida")]);
        }

        if (tamanho is < 1 or > 100)
        {
            throw new ValidacaoException("Parâmetros de paginação inválidos", [new DetalheErro("tamanho", "invalido")]);
        }

        var query = db.Beneficiarios.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        if (planoId.HasValue)
        {
            query = query.Where(b => b.PlanoId == planoId.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var dados = await query
            .OrderBy(b => b.NomeCompleto)
            .ThenBy(b => b.Id)
            .Skip((pagina - 1) * tamanho)
            .Take(tamanho)
            .ToListAsync(cancellationToken);

        var itens = dados.Select(BeneficiarioResponse.De).ToList();

        return new EnvelopePaginado<BeneficiarioResponse>(itens, pagina, tamanho, total);
    }

    public async Task<Beneficiario> ObterAsync(Guid id, CancellationToken cancellationToken)
    {
        return await db.Beneficiarios.FirstOrDefaultAsync(b => b.Id == id, cancellationToken)
               ?? throw new NaoEncontradoException("Beneficiário não encontrado");
    }

    public async Task<Beneficiario> CriarAsync(BeneficiarioCriarDados dados, CancellationToken cancellationToken)
    {
        await ValidarPlanoExistenteAsync(dados.PlanoId, cancellationToken);

        var beneficiario = new Beneficiario(
            dados.NomeCompleto,
            dados.Cpf,
            dados.DataNascimento,
            dados.PlanoId);

        await GarantirUnicidadeAsync(beneficiario, cancellationToken);

        db.Beneficiarios.Add(beneficiario);
        await SalvarAsync(cancellationToken);

        return beneficiario;
    }

    public async Task<Beneficiario> AtualizarAsync(
        Guid id,
        BeneficiarioAtualizarDados dados,
        CancellationToken cancellationToken)
    {
        var beneficiario = await ObterAsync(id, cancellationToken);

        await ValidarPlanoExistenteAsync(dados.PlanoId, cancellationToken);

        beneficiario.Atualizar(
            dados.NomeCompleto,
            dados.DataNascimento,
            dados.PlanoId,
            dados.Status);

        await SalvarAsync(cancellationToken);

        return beneficiario;
    }

    public async Task ExcluirAsync(Guid id, CancellationToken cancellationToken)
    {
        var beneficiario = await ObterAsync(id, cancellationToken);

        beneficiario.Excluir();
        await SalvarAsync(cancellationToken);
    }

    private async Task ValidarPlanoExistenteAsync(Guid planoId, CancellationToken cancellationToken)
    {
        var existe = await db.Planos.AnyAsync(p => p.Id == planoId, cancellationToken);
        if (!existe)
        {
            throw new NaoProcessavelException(
                "O plano informado não existe",
                [new DetalheErro("plano_id", "inexistente")]);
        }
    }

    private async Task GarantirUnicidadeAsync(Beneficiario beneficiario, CancellationToken cancellationToken)
    {
        var conflito = await db.Beneficiarios
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(b => b.Id != beneficiario.Id)
            .Where(b => b.Cpf == beneficiario.Cpf)
            .FirstOrDefaultAsync(cancellationToken);

        if (conflito is not null)
        {
            throw new ConflitoException(
                "Já existe beneficiário cadastrado com esse CPF",
                [new DetalheErro("cpf", "duplicado")]);
        }
    }

    private async Task SalvarAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException excecao) when (EhViolacaoDeUnicidade(excecao))
        {
            throw new ConflitoException(
                "Já existe beneficiário cadastrado com esse CPF",
                [new DetalheErro("cpf", "duplicado")]);
        }
    }

    private static bool EhViolacaoDeUnicidade(DbUpdateException excecao) =>
        excecao.InnerException is PostgresException postgres &&
        postgres.SqlState == CodigoViolacaoDeUnicidade;
}

public sealed record BeneficiarioCriarDados(
    string? NomeCompleto,
    string? Cpf,
    DateOnly DataNascimento,
    Guid PlanoId);

public sealed record BeneficiarioAtualizarDados(
    string? NomeCompleto,
    DateOnly DataNascimento,
    Guid PlanoId,
    StatusBeneficiario Status);
