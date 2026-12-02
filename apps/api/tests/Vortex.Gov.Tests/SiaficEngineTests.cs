using Vortex.Gov.Cadastros.Domain;
using Vortex.Gov.Contabilidade.Domain;
using Vortex.Gov.Contabilidade.Services;

namespace Vortex.Gov.Tests;

public class SiaficEngineTests
{
    private static ContaContabil Analitica(string codigo, string titulo) => new()
    {
        Codigo = codigo,
        Titulo = titulo,
        Classe = 1,
        NaturezaSaldo = NaturezaSaldoConta.Devedora,
        Analitica = true
    };

    private static ContaContabil Sintetica(string codigo, string titulo) => new()
    {
        Codigo = codigo,
        Titulo = titulo,
        Classe = 1,
        NaturezaSaldo = NaturezaSaldoConta.Devedora,
        Analitica = false
    };

    [Fact]
    public void PartidasDobradas_Balanceadas_EmContasAnaliticas_DeveValidar()
    {
        var c1 = Analitica("6.2.2.1.1.00.00", "Crédito Disponível");
        var c2 = Analitica("6.2.2.1.3.01.00", "Crédito Empenhado a Liquidar");

        var (valido, erro) = PartidaDobradaValidator.Validar([
            new PartidaInput(c1, NaturezaPartida.Debito, 120_030.24m),
            new PartidaInput(c2, NaturezaPartida.Credito, 120_030.24m)
        ]);

        Assert.True(valido);
        Assert.Null(erro);
    }

    [Fact]
    public void PartidasDobradas_Desbalanceadas_DeveRejeitar()
    {
        var c1 = Analitica("6.2.2.1.1.00.00", "Crédito Disponível");
        var c2 = Analitica("6.2.2.1.3.01.00", "Crédito Empenhado");

        var (valido, erro) = PartidaDobradaValidator.Validar([
            new PartidaInput(c1, NaturezaPartida.Debito, 1000m),
            new PartidaInput(c2, NaturezaPartida.Credito, 900m)
        ]);

        Assert.False(valido);
        Assert.Contains("desbalanceadas", erro, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PartidasDobradas_EmContaSintetica_DeveRejeitarConformeSiafic()
    {
        var sintetica = Sintetica("1.0.0.0.0.00.00", "ATIVO");
        var analitica = Analitica("1.1.1.1.1.01.00", "Caixa");

        var (valido, erro) = PartidaDobradaValidator.Validar([
            new PartidaInput(sintetica, NaturezaPartida.Debito, 500m),
            new PartidaInput(analitica, NaturezaPartida.Credito, 500m)
        ]);

        Assert.False(valido);
        Assert.Contains("sintética", erro, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CalendarioSiafic_MesAnterior_PermitidoAteDia25_BloqueadoDia26()
    {
        var fatoOutubro = new DateOnly(2026, 10, 15);

        var (perm25, _) = CalendarioSiaficValidator.ValidarDataLancamento(fatoOutubro, new DateOnly(2026, 11, 25));
        var (perm26, motivo26) = CalendarioSiaficValidator.ValidarDataLancamento(fatoOutubro, new DateOnly(2026, 11, 26));

        Assert.True(perm25);
        Assert.False(perm26);
        Assert.Contains("25/11/2026", motivo26);
    }

    [Fact]
    public void CalendarioSiafic_DezembroAnoAnterior_PermitidoAte30Jan_Bloqueado31Jan()
    {
        var fatoDez = new DateOnly(2025, 12, 20);

        var (perm30, _) = CalendarioSiaficValidator.ValidarDataLancamento(fatoDez, new DateOnly(2026, 1, 30));
        var (perm31, motivo31) = CalendarioSiaficValidator.ValidarDataLancamento(fatoDez, new DateOnly(2026, 1, 31));

        Assert.True(perm30);
        Assert.False(perm31);
        Assert.Contains("30/01/2026", motivo31);
    }

    [Fact]
    public void CalendarioSiafic_AjusteAnual_PermitidoAteFimDeFevereiro()
    {
        var fatoAnoAnterior = new DateOnly(2025, 12, 31);

        var (perm28Fev, _) = CalendarioSiaficValidator.ValidarDataLancamento(fatoAnoAnterior, new DateOnly(2026, 2, 28), ehAjusteAnual: true);
        var (perm01Mar, motivo01Mar) = CalendarioSiaficValidator.ValidarDataLancamento(fatoAnoAnterior, new DateOnly(2026, 3, 1), ehAjusteAnual: true);

        Assert.True(perm28Fev);
        Assert.False(perm01Mar);
        Assert.Contains("28/02/2026", motivo01Mar);
    }

    [Fact]
    public void OfxParser_DeveExtrairTransacoesCreditoEDebito()
    {
        const string ofx = """
            <OFX>
              <BANKMSGSRSV1>
                <STMTTRNRS>
                  <STMTRS>
                    <BANKTRANLIST>
                      <STMTTRN>
                        <TRNTYPE>CREDIT
                        <DTPOSTED>20261201120000
                        <TRNAMT>125000.50
                        <FITID>FPM-20261201
                        <MEMO>REPASSE FPM 1 DECENDIO
                      </STMTTRN>
                      <STMTTRN>
                        <TRNTYPE>DEBIT
                        <DTPOSTED>20261201140000
                        <TRNAMT>-10002.52
                        <FITID>OB-20261201
                        <MEMO>PAGAMENTO FORNECEDOR VORTEX
                      </STMTTRN>
                    </BANKTRANLIST>
                  </STMTRS>
                </STMTTRNRS>
              </BANKMSGSRSV1>
            </OFX>
            """;

        var list = OfxParser.Parse(ofx);
        Assert.Equal(2, list.Count);
        Assert.Equal("C", list[0].Tipo);
        Assert.Equal(125000.50m, list[0].Valor);
        Assert.Equal("FPM-20261201", list[0].FitId);
        Assert.Equal("D", list[1].Tipo);
        Assert.Equal(10002.52m, list[1].Valor);
    }
}
