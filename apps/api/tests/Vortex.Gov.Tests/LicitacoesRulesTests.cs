using Vortex.Gov.Cadastros.Domain;
using Vortex.Gov.Licitacoes.Domain;
using Vortex.Gov.Licitacoes.Services;

namespace Vortex.Gov.Tests;

public class LicitacoesRulesTests
{
    [Fact]
    public void CalcularPrecoMedio_DeveCalcularMediaComDuasCasas()
    {
        var media = LicitacaoRulesService.CalcularPrecoMedio([100.00m, 110.50m, 119.50m]);
        Assert.Equal(110.00m, media);
    }

    [Fact]
    public void JulgarPropostas_Pregao_DeveDetectarEmpateFictoMeEppAte5PorCento()
    {
        var grande = new Credor { Documento = "60701190000104", RazaoSocial = "Grande S/A", Porte = PorteEmpresa.Demais };
        var epp = new Credor { Documento = "11222333000181", RazaoSocial = "Vortex EPP", Porte = PorteEmpresa.Epp };
        var meFora = new Credor { Documento = "45997418000153", RazaoSocial = "Outra ME", Porte = PorteEmpresa.Me };

        var propostas = new List<PropostaLicitante>
        {
            new() { Credor = grande, ValorGlobalOfertado = 100_000m },
            new() { Credor = epp, ValorGlobalOfertado = 104_900m },    // +4,9% -> empate ficto!
            new() { Credor = meFora, ValorGlobalOfertado = 106_000m }  // +6,0% -> fora da faixa
        };

        var res = LicitacaoRulesService.JulgarPropostas(ModalidadeLicitacao.PregaoEletronico, propostas);

        Assert.Equal(grande.RazaoSocial, res.MelhorProposta?.Credor?.RazaoSocial);
        Assert.Single(res.EmpatesFictosMeEpp);
        Assert.Equal(epp.RazaoSocial, res.EmpatesFictosMeEpp[0].Credor?.RazaoSocial);
    }

    [Fact]
    public void ValidarSaldoContratacao_DeveImpedirContratarAcimaDoLicitado()
    {
        var proc = new ProcessoLicitatorio
        {
            NumeroProcesso = "PE 057/2026",
            Objeto = "Sistema",
            Status = StatusProcessoLicitatorio.Homologado,
            ValorHomologadoTotal = 110_000m,
            ValorContratadoTotal = 100_000m
        };

        var (ok, erro) = LicitacaoRulesService.ValidarSaldoContratacao(proc, 15_000m);
        Assert.False(ok);
        Assert.Contains("excede o saldo", erro, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarSaldoEmpenhoContrato_DeveImpedirEmpenharAcimaDoContratado()
    {
        var ct = new Contrato
        {
            NumeroContrato = "CT 001/2026",
            Objeto = "Sistema",
            Status = StatusContrato.Vigente,
            ValorOriginal = 100_000m,
            ValorAditivos = 10_000m,
            ValorEmpenhado = 105_000m
        };

        var (ok, erro) = LicitacaoRulesService.ValidarSaldoEmpenhoContrato(ct, 6_000m);
        Assert.False(ok);
        Assert.Contains("saldo a empenhar", erro, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ComissaoLicitacao_ForaDaVigencia_DeveRetornarFalso()
    {
        var com = new ComissaoLicitacao
        {
            Nome = "Comissão 2025",
            PortariaNumero = "01/2025",
            PresidenteOuPregoeiro = "Pregoeiro",
            VigenciaInicio = new DateOnly(2025, 1, 1),
            VigenciaFim = new DateOnly(2025, 12, 31)
        };

        Assert.False(com.EstaVigenteEm(new DateOnly(2026, 1, 10)));
        Assert.True(com.EstaVigenteEm(new DateOnly(2025, 6, 15)));
    }
}
