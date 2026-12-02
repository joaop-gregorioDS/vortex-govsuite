using Vortex.Gov.Cadastros.Domain;
using Vortex.Gov.SharedKernel.Domain;

namespace Vortex.Gov.Contabilidade.Domain;

public enum TipoEmpenho
{
    Ordinario = 1,
    Global = 2,
    Estimativo = 3
}

public enum StatusEmpenho
{
    Empenhado = 1,
    ParcialmenteLiquidado = 2,
    Liquidado = 3,
    Pago = 4,
    Anulado = 5,
    InscritoRestosAPagar = 6
}

public sealed class Empenho : Entity
{
    public int Exercicio { get; set; } = 2026;
    public int Numero { get; set; }
    public string NumeroFormatado => $"{Numero:D4}/{Exercicio}";
    public DateOnly DataEmpenho { get; set; }
    public TipoEmpenho Tipo { get; set; } = TipoEmpenho.Ordinario;
    public StatusEmpenho Status { get; set; } = StatusEmpenho.Empenhado;

    public Guid DotacaoId { get; set; }
    public DotacaoOrcamentaria? Dotacao { get; set; }
    public Guid CredorId { get; set; }
    public Credor? Credor { get; set; }

    public decimal ValorOriginal { get; set; }
    public decimal ValorAnulado { get; set; }
    public decimal ValorLiquidado { get; set; }
    public decimal ValorPago { get; set; }

    public decimal ValorLiquido => ValorOriginal - ValorAnulado;
    public decimal SaldoALiquidar => ValorLiquido - ValorLiquidado;
    public decimal SaldoAPagar => ValorLiquidado - ValorPago;

    public required string Historico { get; set; }
    public string? NumeroProcessoLicitatorio { get; set; } // TR 4.4.33
    public string? ModalidadeLicitacao { get; set; }
    public string? CodigoConvenio { get; set; }
    public Guid? ContratoId { get; set; } // Integração Fase 2

    public ICollection<Liquidacao> Liquidacoes { get; set; } = [];
    public ICollection<Pagamento> Pagamentos { get; set; } = [];
}

public sealed class Liquidacao : Entity
{
    public Guid EmpenhoId { get; set; }
    public Empenho? Empenho { get; set; }
    public int Numero { get; set; }
    public DateOnly DataLiquidacao { get; set; }
    public decimal Valor { get; set; }
    public string? NumeroDocumentoFiscal { get; set; }
    public required string Historico { get; set; }
}

public sealed class Pagamento : Entity
{
    public Guid EmpenhoId { get; set; }
    public Empenho? Empenho { get; set; }
    public Guid ContaBancariaId { get; set; }
    public ContaBancaria? ContaBancaria { get; set; }
    public int NumeroOrdemBancaria { get; set; }
    public DateOnly DataPagamento { get; set; }
    public decimal ValorBruto { get; set; }
    public decimal ValorRetencoes { get; set; }
    public decimal ValorLiquido => ValorBruto - ValorRetencoes;
    public string? DescricaoRetencoes { get; set; } // ex: "ISS 5% + IRRF 1,5%"
    public required string Historico { get; set; }
}

public enum TipoRestosAPagar
{
    Processado = 1,
    NaoProcessado = 2
}

public sealed class RestosAPagar : Entity
{
    public int ExercicioOrigem { get; set; }
    public Guid EmpenhoId { get; set; }
    public Empenho? Empenho { get; set; }
    public TipoRestosAPagar Tipo { get; set; }
    public decimal ValorInscrito { get; set; }
    public decimal ValorPago { get; set; }
    public decimal ValorCancelado { get; set; }
    public DateOnly DataInscricao { get; set; }
    public bool Cancelado { get; set; }
    public string? MotivoCancelamento { get; set; }
}
