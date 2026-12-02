using Vortex.Gov.SharedKernel.Domain;

namespace Vortex.Gov.Cadastros.Domain;

public enum TipoPessoa
{
    Fisica = 1,
    Juridica = 2
}

public enum PorteEmpresa
{
    NaoAplicavel = 0,
    Mei = 1,
    Me = 2,
    Epp = 3,
    Demais = 4
}

/// <summary>
/// Cadastro unificado de Credores/Fornecedores compartilhado entre Contabilidade, Licitações, Almoxarifado e Patrimônio (TR 4.7.9).
/// </summary>
public sealed class Credor : Entity, ISoftDeletable
{
    public TipoPessoa TipoPessoa { get; set; } = TipoPessoa.Juridica;
    public required string Documento { get; set; } // CPF (11) ou CNPJ (14) somente dígitos
    public required string RazaoSocial { get; set; }
    public string? NomeFantasia { get; set; }
    public PorteEmpresa Porte { get; set; } = PorteEmpresa.Demais;
    public string? CnaePrincipal { get; set; }
    public string? Email { get; set; }
    public string? Telefone { get; set; }
    public string? Municipio { get; set; }
    public string? Uf { get; set; }
    public string? BancoCodigo { get; set; }
    public string? Agencia { get; set; }
    public string? ContaCorrente { get; set; }
    public string? NumeroCrc { get; set; }
    public DateOnly? ValidadeCrc { get; set; }
    public bool IsActive { get; set; } = true;
}
