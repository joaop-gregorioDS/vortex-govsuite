using Vortex.Gov.SharedKernel.Domain;

namespace Vortex.Gov.Almoxarifado.Domain;

public sealed class AlmoxarifadoLocal : Entity, ISoftDeletable
{
    public required string Codigo { get; set; }
    public required string Nome { get; set; }
    public string? Responsavel { get; set; }
    public bool InventarioAberto { get; set; } // TR 4.9.16: bloqueia movimentações durante inventário
    public bool IsActive { get; set; } = true;
}

public sealed class Material : Entity, ISoftDeletable
{
    public Guid AlmoxarifadoId { get; set; }
    public AlmoxarifadoLocal? Almoxarifado { get; set; }
    public required string Codigo { get; set; }
    public required string Descricao { get; set; }
    public required string Unidade { get; set; }
    public string? LocalizacaoFisica { get; set; } // Depósito / Estante / Prateleira (TR 4.9.10)
    public decimal EstoqueMinimo { get; set; }
    public decimal EstoqueMaximo { get; set; }
    public decimal QuantidadeAtual { get; set; }
    public decimal CustoMedioPonderado { get; set; }
    public decimal ValorTotalEstoque => Math.Round(QuantidadeAtual * CustoMedioPonderado, 2);
    public bool AbaixoDoMinimo => QuantidadeAtual <= EstoqueMinimo;
    public bool IsActive { get; set; } = true;
}

public enum TipoMovimentoEstoque
{
    EntradaCompra = 1,
    EntradaDoacao = 2,
    EntradaDevolucao = 3,
    SaidaRequisicao = 4,
    Transferencia = 5
}

public sealed class MovimentoEstoque : Entity
{
    public Guid AlmoxarifadoId { get; set; }
    public AlmoxarifadoLocal? Almoxarifado { get; set; }
    public Guid MaterialId { get; set; }
    public Material? Material { get; set; }
    public TipoMovimentoEstoque Tipo { get; set; }
    public DateOnly DataMovimento { get; set; }
    public decimal Quantidade { get; set; }
    public decimal ValorUnitario { get; set; }
    public decimal ValorTotal => Math.Round(Quantidade * ValorUnitario, 2);
    public string? CentroCusto { get; set; } // TR 4.9.11
    public string? DocumentoReferencia { get; set; } // NF ou Ordem de Fornecimento
    public string? Observacao { get; set; }
}
