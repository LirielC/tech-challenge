using Desafio.Api.Dominio;

namespace Desafio.Api.Tests;

public class DominioTests
{
    private static readonly Guid PlanoId = Guid.NewGuid();
    private static readonly DateOnly Nascimento = new(1990, 5, 12);

    [Fact]
    public void Beneficiario_deve_normalizar_dados_e_iniciar_ativo()
    {
        var beneficiario = new Beneficiario("  Maria da Silva  ", " 52998224725 ", Nascimento, PlanoId);

        Assert.Equal("Maria da Silva", beneficiario.NomeCompleto);
        Assert.Equal("52998224725", beneficiario.Cpf);
        Assert.Equal(StatusBeneficiario.ATIVO, beneficiario.Status);
        Assert.Equal(PlanoId, beneficiario.PlanoId);
        Assert.Null(beneficiario.ExcluidoEm);
    }

    [Fact]
    public void Beneficiario_deve_rejeitar_dados_obrigatorios_invalidos()
    {
        var excecao = Assert.Throws<ValidacaoException>(() =>
            new Beneficiario(null, null, DateOnly.FromDateTime(DateTime.UtcNow), Guid.Empty));

        Assert.Contains(excecao.Detalhes, d => d.Campo == "nome_completo" && d.Regra == "obrigatorio");
        Assert.Contains(excecao.Detalhes, d => d.Campo == "cpf" && d.Regra == "obrigatorio");
        Assert.Contains(excecao.Detalhes, d => d.Campo == "data_nascimento" && d.Regra == "invalida");
        Assert.Contains(excecao.Detalhes, d => d.Campo == "plano_id" && d.Regra == "obrigatorio");
    }

    [Theory]
    [InlineData("")]
    [InlineData("12")]
    [InlineData("52998224724")]
    [InlineData("5299822472a")]
    [InlineData("11111111111")]
    public void ValidarCpf_deve_rejeitar_formatos_invalidos(string cpf) =>
        Assert.False(Beneficiario.ValidarCpf(cpf));

    [Fact]
    public void Beneficiario_inativo_so_deve_permitir_reativacao_sem_alterar_dados()
    {
        var beneficiario = new Beneficiario("Maria da Silva", "52998224725", Nascimento, PlanoId);
        beneficiario.Atualizar(beneficiario.NomeCompleto, beneficiario.DataNascimento, PlanoId, StatusBeneficiario.INATIVO);

        var excecao = Assert.Throws<ConflitoException>(() =>
            beneficiario.Atualizar("Outro Nome", Nascimento, PlanoId, StatusBeneficiario.INATIVO));

        Assert.Equal("congelado", Assert.Single(excecao.Detalhes).Regra);
    }

    [Fact]
    public void Beneficiario_deve_rejeitar_atualizacao_invalida_e_poder_ser_excluido()
    {
        var beneficiario = new Beneficiario("Maria da Silva", "52998224725", Nascimento, PlanoId);

        var excecao = Assert.Throws<ValidacaoException>(() =>
            beneficiario.Atualizar("x", DateOnly.FromDateTime(DateTime.UtcNow), Guid.Empty, StatusBeneficiario.ATIVO));

        Assert.Equal(3, excecao.Detalhes.Count);
        beneficiario.Excluir();
        Assert.NotNull(beneficiario.ExcluidoEm);
    }

    [Fact]
    public void Beneficiario_deve_rejeitar_nome_fora_do_limite()
    {
        var excecao = Assert.Throws<ValidacaoException>(() =>
            new Beneficiario(new string('a', 121), "52998224725", Nascimento, PlanoId));

        Assert.Equal("tamanho_invalido", Assert.Single(excecao.Detalhes).Regra);
    }

    [Fact]
    public void ValidarCpf_deve_rejeitar_digito_verificador_final_invalido()
    {
        Assert.False(Beneficiario.ValidarCpf("52998224735"));
    }

    [Fact]
    public void Plano_deve_normalizar_dados_e_ser_excluido_logicamente()
    {
        var plano = new Plano("  Bronze  ", " 123456 ");

        Assert.Equal("Bronze", plano.Nome);
        Assert.Equal("123456", plano.CodigoRegistroAns);
        plano.Excluir();
        Assert.NotNull(plano.ExcluidoEm);
    }

    [Fact]
    public void Plano_deve_rejeitar_nome_e_codigo_invalidos()
    {
        var excecao = Assert.Throws<ValidacaoException>(() => new Plano("ab", "abc"));

        Assert.Contains(excecao.Detalhes, d => d.Campo == "nome" && d.Regra == "tamanho_invalido");
        Assert.Contains(excecao.Detalhes, d => d.Campo == "codigo_registro_ans" && d.Regra == "formato_invalido");
    }

    [Fact]
    public void Plano_deve_rejeitar_campos_obrigatorios_vazios()
    {
        var excecao = Assert.Throws<ValidacaoException>(() => new Plano(null, null));

        Assert.Contains(excecao.Detalhes, d => d.Campo == "nome" && d.Regra == "obrigatorio");
        Assert.Contains(excecao.Detalhes, d => d.Campo == "codigo_registro_ans" && d.Regra == "obrigatorio");
    }
}
