using Vortex.Gov.SharedKernel.Domain;

namespace Vortex.Gov.Cadastros.Domain;

public sealed class FonteRecurso : Entity, ISoftDeletable
{
    public required string Codigo { get; set; } // ex: "15000000"
    public required string Descricao { get; set; }
    public bool VinculadoEducacao { get; set; }
    public bool VinculadoSaude { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ClassificacaoFuncional : Entity, ISoftDeletable
{
    public required string FuncaoCodigo { get; set; } // ex: "04"
    public required string FuncaoNome { get; set; }   // ex: "Administração"
    public required string SubfuncaoCodigo { get; set; } // ex: "122"
    public required string SubfuncaoNome { get; set; }   // ex: "Administração Geral"
    public bool IsActive { get; set; } = true;
}

public sealed class ProgramaGoverno : Entity, ISoftDeletable
{
    public int Exercicio { get; set; } = 2026;
    public required string Codigo { get; set; } // ex: "0002"
    public required string Nome { get; set; }
    public string? Objetivo { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class AcaoGoverno : Entity, ISoftDeletable
{
    public Guid ProgramaId { get; set; }
    public ProgramaGoverno? Programa { get; set; }
    public required string Codigo { get; set; } // ex: "2.087"
    public required string Tipo { get; set; }   // Projeto, Atividade, OperacaoEspecial
    public required string Nome { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class NaturezaDespesa : Entity, ISoftDeletable
{
    public required string Codigo { get; set; } // ex: "3.3.90.40.11"
    public required string Descricao { get; set; }
    public string CategoriaEconomica => Codigo.StartsWith('4') ? "Capital" : "Corrente";
    public bool PermiteLancamento { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public sealed class NaturezaReceita : Entity, ISoftDeletable
{
    public required string Codigo { get; set; } // ex: "1.1.1.2.50.0.1"
    public required string Descricao { get; set; }
    public bool PermiteLancamento { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public enum NaturezaSaldoConta
{
    Devedora = 1,
    Credora = 2,
    Mista = 3
}

/// <summary>
/// Plano de Contas Aplicado ao Setor Público - PCASP (TR 4.4.45 e SIAFIC art. 4º §4º).
/// </summary>
public sealed class ContaContabil : Entity, ISoftDeletable
{
    public required string Codigo { get; set; } // ex: "1.1.1.1.1.01.00"
    public required string Titulo { get; set; }
    public int Classe { get; set; } // 1..8
    public NaturezaSaldoConta NaturezaSaldo { get; set; }
    public bool Analitica { get; set; } // SIAFIC: somente contas analíticas aceitam lançamentos
    public string? Subsistema { get; set; } // Patrimonial, Orcamentario, Controle
    public bool IsActive { get; set; } = true;
}
