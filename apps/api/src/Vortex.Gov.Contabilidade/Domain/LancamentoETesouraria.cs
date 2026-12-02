using Vortex.Gov.Cadastros.Domain;
using Vortex.Gov.SharedKernel.Domain;

namespace Vortex.Gov.Contabilidade.Domain;

public enum NaturezaPartida
{
    Debito = 1,
    Credito = 2
}

/// <summary>
/// Lançamento contábil imutável em partidas dobradas (SIAFIC art. 4º §§1º, 4º, 6º, 10º e art. 5º).
/// Nunca sofre UPDATE/DELETE; correções ocorrem apenas por novo lançamento de estorno.
/// </summary>
public sealed class LancamentoContabil : Entity
{
    public int Exercicio { get; set; } = 2026;
    public long NumeroControle { get; set; } // art. 4º §6º VI
    public DateOnly DataLancamento { get; set; }
    public required string EventoCodigo { get; set; } // ex: "EMP_EMISSAO", "LIQ_DESPESA", "PAG_DESPESA", "ESTORNO"
    public required string Historico { get; set; }
    public string? DocumentoSuporte { get; set; }
    public string SistemaIdentificacao { get; set; } = "Vortex GovSuite — Vortex Tecnologia"; // art. 9º III
    public bool EhEstorno { get; set; }
    public Guid? LancamentoEstornadoId { get; set; }

    public ICollection<PartidaContabil> Partidas { get; set; } = [];
}

public sealed class PartidaContabil
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid LancamentoContabilId { get; set; }
    public LancamentoContabil? LancamentoContabil { get; set; }
    public Guid ContaContabilId { get; set; }
    public ContaContabil? ContaContabil { get; set; }
    public NaturezaPartida Natureza { get; set; }
    public decimal Valor { get; set; }
}

public sealed class ContaBancaria : Entity, ISoftDeletable
{
    public required string CodigoBanco { get; set; } // ex: "001" BB, "104" Caixa
    public required string NomeBanco { get; set; }
    public required string Agencia { get; set; }
    public required string NumeroConta { get; set; }
    public required string Descricao { get; set; }
    public Guid FonteRecursoId { get; set; }
    public FonteRecurso? FonteRecurso { get; set; }
    public decimal SaldoInicial { get; set; }
    public decimal SaldoAtual { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class MovimentoBancario : Entity
{
    public Guid ContaBancariaId { get; set; }
    public ContaBancaria? ContaBancaria { get; set; }
    public DateOnly DataMovimento { get; set; }
    public required string Tipo { get; set; } // "C" Crédito (Entrada) ou "D" Débito (Saída)
    public decimal Valor { get; set; }
    public required string Historico { get; set; }
    public string? FitIdOfx { get; set; }
    public bool Conciliado { get; set; }
}
