using Vortex.Gov.Cadastros.Domain;
using Vortex.Gov.SharedKernel.Domain;

namespace Vortex.Gov.Contabilidade.Domain;

public enum TipoCreditoAdicional
{
    Suplementar = 1,
    Especial = 2,
    Extraordinario = 3
}

public sealed class DotacaoOrcamentaria : Entity
{
    public int Exercicio { get; set; } = 2026;
    public required string CodigoReduzido { get; set; } // ex: "0001"
    public Guid UnidadeOrcamentariaId { get; set; }
    public UnidadeOrcamentaria? UnidadeOrcamentaria { get; set; }
    public Guid ClassificacaoFuncionalId { get; set; }
    public ClassificacaoFuncional? ClassificacaoFuncional { get; set; }
    public Guid AcaoGovernoId { get; set; }
    public AcaoGoverno? AcaoGoverno { get; set; }
    public Guid NaturezaDespesaId { get; set; }
    public NaturezaDespesa? NaturezaDespesa { get; set; }
    public Guid FonteRecursoId { get; set; }
    public FonteRecurso? FonteRecurso { get; set; }

    public decimal ValorInicial { get; set; }
    public decimal ValorSuplementado { get; set; }
    public decimal ValorAnulado { get; set; }
    public decimal ValorEmpenhado { get; set; }

    public decimal ValorAtualizado => ValorInicial + ValorSuplementado - ValorAnulado;
    public decimal SaldoDisponivel => ValorAtualizado - ValorEmpenhado;
}

public sealed class CreditoAdicional : Entity
{
    public int Exercicio { get; set; } = 2026;
    public Guid DotacaoId { get; set; }
    public DotacaoOrcamentaria? Dotacao { get; set; }
    public TipoCreditoAdicional Tipo { get; set; } = TipoCreditoAdicional.Suplementar;
    public required string AtoAutorizativo { get; set; } // ex: "Decreto nº 014/2026 - Lei 1.380/2026"
    public DateOnly DataAto { get; set; }
    public decimal Valor { get; set; }
    public required string Justificativa { get; set; }
}

public sealed class PrevisaoReceita : Entity
{
    public int Exercicio { get; set; } = 2026;
    public Guid NaturezaReceitaId { get; set; }
    public NaturezaReceita? NaturezaReceita { get; set; }
    public Guid FonteRecursoId { get; set; }
    public FonteRecurso? FonteRecurso { get; set; }
    public decimal ValorPrevisto { get; set; }
    public decimal ValorArrecadado { get; set; }
}

public sealed class ArrecadacaoReceita : Entity
{
    public int Exercicio { get; set; } = 2026;
    public Guid PrevisaoReceitaId { get; set; }
    public PrevisaoReceita? PrevisaoReceita { get; set; }
    public Guid? ContaBancariaId { get; set; }
    public ContaBancaria? ContaBancaria { get; set; }
    public DateOnly DataArrecadacao { get; set; }
    public decimal Valor { get; set; }
    public required string Historico { get; set; }
    public string? Origem { get; set; } // "Manual" ou "OFX"
}
