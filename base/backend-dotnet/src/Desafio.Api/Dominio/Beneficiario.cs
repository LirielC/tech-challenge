namespace Desafio.Api.Dominio;

public enum StatusBeneficiario
{
    ATIVO,
    INATIVO
}

public class Beneficiario
{
    private Beneficiario()
    {
    }

    public Beneficiario(string? nomeCompleto, string? cpf, DateOnly dataNascimento, Guid planoId)
        : this(Guid.NewGuid(), nomeCompleto, cpf, dataNascimento, planoId)
    {
    }

    public Beneficiario(Guid id, string? nomeCompleto, string? cpf, DateOnly dataNascimento, Guid planoId)
    {
        Id = id;
        Status = StatusBeneficiario.ATIVO;
        DataCadastro = DateTime.UtcNow;
        DefinirDados(nomeCompleto, cpf, dataNascimento, planoId);
    }

    public Guid Id { get; private set; }

    public string NomeCompleto { get; private set; } = null!;

    public string Cpf { get; private set; } = null!;

    public DateOnly DataNascimento { get; private set; }

    public StatusBeneficiario Status { get; private set; }

    public Guid PlanoId { get; private set; }

    public Plano? Plano { get; set; }

    public DateTime DataCadastro { get; private set; }

    public DateTime? ExcluidoEm { get; private set; }

    public void DefinirDados(string? nomeCompleto, string? cpf, DateOnly dataNascimento, Guid planoId)
    {
        nomeCompleto = nomeCompleto?.Trim() ?? string.Empty;
        cpf = cpf?.Trim() ?? string.Empty;

        var detalhes = new List<DetalheErro>();

        if (nomeCompleto.Length == 0)
        {
            detalhes.Add(new DetalheErro("nome_completo", "obrigatorio"));
        }
        else if (nomeCompleto.Length is < 3 or > 120)
        {
            detalhes.Add(new DetalheErro("nome_completo", "tamanho_invalido"));
        }

        if (cpf.Length == 0)
        {
            detalhes.Add(new DetalheErro("cpf", "obrigatorio"));
        }
        else if (!ValidarCpf(cpf))
        {
            detalhes.Add(new DetalheErro("cpf", "invalido"));
        }

        if (dataNascimento >= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            detalhes.Add(new DetalheErro("data_nascimento", "invalida"));
        }

        if (planoId == Guid.Empty)
        {
            detalhes.Add(new DetalheErro("plano_id", "obrigatorio"));
        }

        if (detalhes.Count > 0)
        {
            throw new ValidacaoException("Dados do beneficiário inválidos", detalhes);
        }

        NomeCompleto = nomeCompleto;
        Cpf = cpf;
        DataNascimento = dataNascimento;
        PlanoId = planoId;
    }

    public void Atualizar(string? nomeCompleto, DateOnly dataNascimento, Guid planoId, StatusBeneficiario status)
    {
        nomeCompleto = nomeCompleto?.Trim() ?? string.Empty;

        if (Status == StatusBeneficiario.INATIVO)
        {
            var alterouNome = !string.Equals(NomeCompleto, nomeCompleto, StringComparison.Ordinal);
            var alterouData = DataNascimento != dataNascimento;
            var alterouPlano = PlanoId != planoId;

            if (alterouNome || alterouData || alterouPlano)
            {
                throw new ConflitoException(
                    "Beneficiário inativo é um registro congelado e não pode ter dados cadastrais alterados",
                    [new DetalheErro("status", "congelado")]);
            }
        }

        var detalhes = new List<DetalheErro>();

        if (nomeCompleto.Length == 0)
        {
            detalhes.Add(new DetalheErro("nome_completo", "obrigatorio"));
        }
        else if (nomeCompleto.Length is < 3 or > 120)
        {
            detalhes.Add(new DetalheErro("nome_completo", "tamanho_invalido"));
        }

        if (dataNascimento >= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            detalhes.Add(new DetalheErro("data_nascimento", "invalida"));
        }

        if (planoId == Guid.Empty)
        {
            detalhes.Add(new DetalheErro("plano_id", "obrigatorio"));
        }

        if (detalhes.Count > 0)
        {
            throw new ValidacaoException("Dados do beneficiário inválidos", detalhes);
        }

        NomeCompleto = nomeCompleto;
        DataNascimento = dataNascimento;
        PlanoId = planoId;
        Status = status;
    }

    public void Excluir() => ExcluidoEm = DateTime.UtcNow;

    public static bool ValidarCpf(string? cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf))
        {
            return false;
        }

        cpf = cpf.Trim();

        if (cpf.Length != 11 || !cpf.All(char.IsDigit))
        {
            return false;
        }

        if (cpf.Distinct().Count() == 1)
        {
            return false;
        }

        var digitos = cpf.Select(c => c - '0').ToList();

        if (CalcularDigito(digitos, 10) != digitos[9])
        {
            return false;
        }

        if (CalcularDigito(digitos, 11) != digitos[10])
        {
            return false;
        }

        return true;
    }

    private static int CalcularDigito(IReadOnlyList<int> digitos, int pesoInicial)
    {
        var soma = 0;
        for (var i = 0; i < pesoInicial - 1; i++)
        {
            soma += digitos[i] * (pesoInicial - i);
        }

        var resto = (soma * 10) % 11;
        return resto == 10 ? 0 : resto;
    }
}
