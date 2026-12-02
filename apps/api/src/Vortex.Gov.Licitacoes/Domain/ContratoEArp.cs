using Vortex.Gov.Cadastros.Domain;
using Vortex.Gov.SharedKernel.Domain;

namespace Vortex.Gov.Licitacoes.Domain;

public enum StatusContrato
{
    Vigente = 1,
    Encerrado = 2,
    Rescindido = 3
}

public sealed class Contrato : Entity
{
    public int Exercicio { get; set; } = 2026;
    public required string NumeroContrato { get; set; } // ex: "CT 001/2026"
    public Guid ProcessoId { get; set; }
    public ProcessoLicitatorio? Processo { get; set; }
    public Guid CredorId { get; set; }
    public Credor? Credor { get; set; }
    public Guid? DotacaoId { get; set; }

    public required string Objeto { get; set; }
    public DateOnly DataAssinatura { get; set; }
    public DateOnly VigenciaInicio { get; set; }
    public DateOnly VigenciaFim { get; set; }
    public string? FiscalNome { get; set; }
    public string? FiscalPortaria { get; set; }
    public StatusContrato Status { get; set; } = StatusContrato.Vigente;

    public decimal ValorOriginal { get; set; }
    public decimal ValorAditivos { get; set; }
    public decimal ValorEmpenhado { get; set; }
    public decimal ValorOrdenado { get; set; }

    public decimal ValorAtualizado => ValorOriginal + ValorAditivos;
    public decimal SaldoAEmpenhar => ValorAtualizado - ValorEmpenhado;
    public decimal SaldoAOrdenar => ValorAtualizado - ValorOrdenado;

    public ICollection<AditivoContrato> Aditivos { get; set; } = [];
    public ICollection<OrdemFornecimento> OrdensFornecimento { get; set; } = [];
}

public sealed class AditivoContrato : Entity
{
    public Guid ContratoId { get; set; }
    public Contrato? Contrato { get; set; }
    public int NumeroAditivo { get; set; }
    public required string Tipo { get; set; } // "Acrescimo", "Supressao", "Prazo"
    public DateOnly DataAssinatura { get; set; }
    public decimal ValorDelta { get; set; } // positivo ou negativo
    public DateOnly? NovaVigenciaFim { get; set; }
    public required string Justificativa { get; set; }
}

public sealed class OrdemFornecimento : Entity
{
    public Guid ContratoId { get; set; }
    public Contrato? Contrato { get; set; }
    public int Numero { get; set; }
    public DateOnly DataEmissao { get; set; }
    public decimal Valor { get; set; }
    public required string DescricaoItens { get; set; }
    public string? LocalEntrega { get; set; }
    public int PrazoEntregaDias { get; set; } = 10;
    public bool Atendida { get; set; }
}

public sealed class AtaRegistroPrecos : Entity
{
    public int Exercicio { get; set; } = 2026;
    public required string NumeroAta { get; set; }
    public Guid ProcessoId { get; set; }
    public ProcessoLicitatorio? Processo { get; set; }
    public Guid CredorId { get; set; }
    public Credor? Credor { get; set; }
    public DateOnly VigenciaInicio { get; set; }
    public DateOnly VigenciaFim { get; set; }
    public decimal ValorRegistrado { get; set; }
    public decimal ValorUtilizado { get; set; }
    public decimal SaldoAta => ValorRegistrado - ValorUtilizado;
}
