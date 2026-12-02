using Vortex.Gov.SharedKernel.Domain;

namespace Vortex.Gov.Patrimonio.Domain;

public enum TipoBemPatrimonial
{
    Movel = 1,
    Imovel = 2,
    Intangivel = 3
}

public enum StatusBemPatrimonial
{
    EmUso = 1,
    EmReparo = 2,
    Inservivel = 3,
    Baixado = 4
}

public sealed class BemPatrimonial : Entity
{
    public required string NumeroTombamento { get; set; } // ex: "PAT-2026-0001"
    public required string Descricao { get; set; }
    public TipoBemPatrimonial Tipo { get; set; } = TipoBemPatrimonial.Movel;
    public required string GrupoClasse { get; set; } // ex: "Equipamentos de Informática", "Veículos"
    public required string SetorLocalizacao { get; set; }
    public required string ResponsavelNome { get; set; }
    public string EstadoConservacao { get; set; } = "Bom";
    public StatusBemPatrimonial Status { get; set; } = StatusBemPatrimonial.EmUso;

    public DateOnly DataAquisicao { get; set; }
    public decimal ValorAquisicao { get; set; }
    public decimal ValorResidual { get; set; }
    public int VidaUtilMeses { get; set; } = 60; // 5 anos padrão TI
    public bool SofreDepreciacao { get; set; } = true;
    public decimal DepreciacaoAcumulada { get; set; }
    public decimal ImpairmentAcumulado { get; set; }
    public DateOnly? UltimaDepreciacaoEm { get; set; }

    public string? NumeroNotaFiscal { get; set; }
    public string? CoordenadasImovel { get; set; } // TR 4.8.50

    public decimal ValorLiquidoContabil =>
        Math.Max(0, ValorAquisicao - DepreciacaoAcumulada - ImpairmentAcumulado);

    public ICollection<MovimentacaoPatrimonial> Historico { get; set; } = [];
}

public sealed class MovimentacaoPatrimonial : Entity
{
    public Guid BemPatrimonialId { get; set; }
    public BemPatrimonial? BemPatrimonial { get; set; }
    public required string Tipo { get; set; } // "TOMBAMENTO", "TRANSFERENCIA", "DEPRECIACAO", "IMPAIRMENT", "BAIXA"
    public DateOnly DataMovimentacao { get; set; }
    public string? Origem { get; set; }
    public string? Destino { get; set; }
    public decimal Valor { get; set; }
    public required string Descricao { get; set; }
}
