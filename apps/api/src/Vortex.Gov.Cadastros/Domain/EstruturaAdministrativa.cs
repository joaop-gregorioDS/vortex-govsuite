using Vortex.Gov.SharedKernel.Domain;

namespace Vortex.Gov.Cadastros.Domain;

public sealed class Entidade : Entity, ISoftDeletable
{
    public required string Codigo { get; set; }
    public required string RazaoSocial { get; set; }
    public required string NomeFantasia { get; set; }
    public required string Cnpj { get; set; }
    public required string Municipio { get; set; }
    public required string Uf { get; set; }
    public string? Endereco { get; set; }
    public string? Cep { get; set; }
    public string? CodigoIbge { get; set; }
    public int ExercicioAtual { get; set; } = 2026;
    public bool IsActive { get; set; } = true;
}

public sealed class Orgao : Entity, ISoftDeletable
{
    public Guid EntidadeId { get; set; }
    public Entidade? Entidade { get; set; }
    public required string Codigo { get; set; } // ex: "02"
    public required string Nome { get; set; }
    public string? Sigla { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<UnidadeOrcamentaria> Unidades { get; set; } = [];
}

public sealed class UnidadeOrcamentaria : Entity, ISoftDeletable
{
    public Guid OrgaoId { get; set; }
    public Orgao? Orgao { get; set; }
    public required string Codigo { get; set; } // ex: "0201" ou "1701"
    public required string Nome { get; set; }
    public string? OrdenadorNome { get; set; }
    public string? OrdenadorCpf { get; set; }
    public bool IsActive { get; set; } = true;
}
