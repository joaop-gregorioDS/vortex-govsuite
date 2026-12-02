using Vortex.Gov.Almoxarifado.Domain;
using Vortex.Gov.Almoxarifado.Services;
using Vortex.Gov.Patrimonio.Domain;
using Vortex.Gov.Patrimonio.Services;

namespace Vortex.Gov.Tests;

public class AlmoxarifadoPatrimonioTests
{
    [Fact]
    public void CalcularNovoCustoMedio_DeveCalcularMediaPonderadaCorretamente()
    {
        // 10 un a R$ 20 (= 200) + 10 un a R$ 30 (= 300) => 20 un a R$ 25,00
        var novo = AlmoxarifadoRulesService.CalcularNovoCustoMedio(10, 20m, 10, 30m);
        Assert.Equal(25m, novo);
    }

    [Fact]
    public void CalcularCurvaAbc_DeveClassificarItensPorValorDecrescente()
    {
        var itens = new[]
        {
            new Material { Codigo = "M1", Descricao = "Alto Valor", Unidade = "Un", QuantidadeAtual = 10, CustoMedioPonderado = 800m }, // 8000 (80%)
            new Material { Codigo = "M2", Descricao = "Médio Valor", Unidade = "Un", QuantidadeAtual = 10, CustoMedioPonderado = 150m }, // 1500 (15%)
            new Material { Codigo = "M3", Descricao = "Baixo Valor", Unidade = "Un", QuantidadeAtual = 10, CustoMedioPonderado = 50m }   // 500 (5%)
        };

        var abc = AlmoxarifadoRulesService.CalcularCurvaAbc(itens);

        Assert.Equal(3, abc.Count);
        Assert.Equal("A", abc[0].ClasseAbc);
        Assert.Equal("B", abc[1].ClasseAbc);
        Assert.Equal("C", abc[2].ClasseAbc);
    }

    [Fact]
    public void CalcularQuotaDepreciacaoMensal_DeveRespeitarValorResidual()
    {
        var bem = new BemPatrimonial
        {
            NumeroTombamento = "PAT-01",
            Descricao = "Notebook",
            GrupoClasse = "TI",
            SetorLocalizacao = "SEAF",
            ResponsavelNome = "Ana",
            ValorAquisicao = 6_600m,
            ValorResidual = 600m,
            VidaUtilMeses = 60,
            SofreDepreciacao = true,
            DepreciacaoAcumulada = 5_950m // só restam R$ 50 para atingir o valor residual
        };

        var quota = PatrimonioRulesService.CalcularQuotaDepreciacaoMensal(bem);
        Assert.Equal(50m, quota);
    }

    [Fact]
    public void CalcularPerdaImpairment_DeveRetornarDiferencaQuandoValorRecuperavelMenor()
    {
        var bem = new BemPatrimonial
        {
            NumeroTombamento = "PAT-02",
            Descricao = "Veículo",
            GrupoClasse = "Frota",
            SetorLocalizacao = "SMS",
            ResponsavelNome = "João",
            ValorAquisicao = 100_000m,
            DepreciacaoAcumulada = 20_000m // líquido = 80.000
        };

        var perda = PatrimonioRulesService.CalcularPerdaImpairment(bem, 65_000m);
        Assert.Equal(15_000m, perda);
    }
}
