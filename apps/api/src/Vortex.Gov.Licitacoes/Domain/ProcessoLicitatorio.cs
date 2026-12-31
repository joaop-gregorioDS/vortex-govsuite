using Vortex.Gov.Cadastros.Domain;
using Vortex.Gov.SharedKernel.Domain;

namespace Vortex.Gov.Licitacoes.Domain;

public enum ModalidadeLicitacao
{
    PregaoEletronico = 1,
    Concorrencia = 2,
    Dispensa = 3,
    Inexigibilidade = 4,
    AdesaoArp = 5
}

public enum StatusProcessoLicitatorio
{
    Planejamento = 1,
    Publicado = 2,
    EmJulgamento = 3,
    Homologado = 4,
    Revogado = 5
}

public sealed class ComissaoLicitacao : Entity, ISoftDeletable
{
    public required string Nome { get; set; }
    public required string PortariaNumero { get; set; }
    public required string PresidenteOuPregoeiro { get; set; }
    public string? EquipeApoio { get; set; }
    public DateOnly VigenciaInicio { get; set; }
    public DateOnly VigenciaFim { get; set; }
    public bool IsActive { get; set; } = true;

    public bool EstaVigenteEm(DateOnly data) => IsActive && data >= VigenciaInicio && data <= VigenciaFim;
}

public sealed class ProcessoLicitatorio : Entity
{
    public int Exercicio { get; set; } = 2026;
    public required string NumeroProcesso { get; set; } // ex: "PE 012/2026"
    public ModalidadeLicitacao Modalidade { get; set; } = ModalidadeLicitacao.PregaoEletronico;
    public StatusProcessoLicitatorio Status { get; set; } = StatusProcessoLicitatorio.Planejamento;
    public required string Objeto { get; set; }
    public DateOnly DataAbertura { get; set; }
    public Guid? ComissaoId { get; set; }
    public ComissaoLicitacao? Comissao { get; set; }
    public Guid? DotacaoId { get; set; }
    public bool ExclusivoMeEpp { get; set; }
    public bool CotaReservadaMeEpp { get; set; }
    public decimal ValorEstimadoTotal { get; set; }
    public decimal ValorHomologadoTotal { get; set; }
    public decimal ValorContratadoTotal { get; set; }
    public DateOnly? DataHomologacao { get; set; }
    public Guid? VencedorCredorId { get; set; }
    public Credor? VencedorCredor { get; set; }

    public decimal SaldoAContratar => Math.Max(0, ValorHomologadoTotal - ValorContratadoTotal);

    public ICollection<ItemLicitacao> Itens { get; set; } = [];
    public ICollection<PropostaLicitante> Propostas { get; set; } = [];
}

public sealed class ItemLicitacao : Entity
{
    public Guid ProcessoId { get; set; }
    public ProcessoLicitatorio? Processo { get; set; }
    public int NumeroItem { get; set; }
    public required string Descricao { get; set; }
    public required string Unidade { get; set; } // ex: "Mês", "Unid"
    public decimal Quantidade { get; set; }
    public decimal PrecoMedioEstimado { get; set; }
    public decimal ValorTotalEstimado => Math.Round(Quantidade * PrecoMedioEstimado, 2);

    public ICollection<CotacaoPreco> Cotacoes { get; set; } = [];
}

public sealed class CotacaoPreco : Entity
{
    public Guid ItemLicitacaoId { get; set; }
    public ItemLicitacao? ItemLicitacao { get; set; }
    public required string Fonte { get; set; } // ex: "Painel de Preços", "Fornecedor A", "TCE-CE"
    public DateOnly DataCotacao { get; set; }
    public decimal ValorUnitario { get; set; }
}

public sealed class PropostaLicitante : Entity
{
    public Guid ProcessoId { get; set; }
    public ProcessoLicitatorio? Processo { get; set; }
    public Guid CredorId { get; set; }
    public Credor? Credor { get; set; }
    public decimal ValorGlobalOfertado { get; set; }
    public DateOnly DataProposta { get; set; }
    public bool Classificada { get; set; } = true;
    public bool Vencedora { get; set; }
    public bool EmEmpateFictoMeEpp { get; set; }
}
