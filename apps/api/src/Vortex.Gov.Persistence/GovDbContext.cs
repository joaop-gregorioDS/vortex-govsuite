using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Vortex.Gov.Almoxarifado.Domain;
using Vortex.Gov.Cadastros.Domain;
using Vortex.Gov.Contabilidade.Domain;
using Vortex.Gov.Identity.Domain;
using Vortex.Gov.Licitacoes.Domain;
using Vortex.Gov.Patrimonio.Domain;
using Vortex.Gov.SharedKernel.Audit;

namespace Vortex.Gov.Persistence;

public sealed class GovDbContext(DbContextOptions<GovDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AccessHistory> AccessHistories => Set<AccessHistory>();

    // Cadastros comuns
    public DbSet<Entidade> Entidades => Set<Entidade>();
    public DbSet<Orgao> Orgaos => Set<Orgao>();
    public DbSet<UnidadeOrcamentaria> UnidadesOrcamentarias => Set<UnidadeOrcamentaria>();
    public DbSet<Credor> Credores => Set<Credor>();
    public DbSet<FonteRecurso> FontesRecurso => Set<FonteRecurso>();
    public DbSet<ClassificacaoFuncional> ClassificacoesFuncionais => Set<ClassificacaoFuncional>();
    public DbSet<ProgramaGoverno> ProgramasGoverno => Set<ProgramaGoverno>();
    public DbSet<AcaoGoverno> AcoesGoverno => Set<AcaoGoverno>();
    public DbSet<NaturezaDespesa> NaturezasDespesa => Set<NaturezaDespesa>();
    public DbSet<NaturezaReceita> NaturezasReceita => Set<NaturezaReceita>();
    public DbSet<ContaContabil> ContasContabeis => Set<ContaContabil>();

    // Fase 1: Orçamento, Contabilidade SIAFIC e Tesouraria
    public DbSet<DotacaoOrcamentaria> DotacoesOrcamentarias => Set<DotacaoOrcamentaria>();
    public DbSet<CreditoAdicional> CreditosAdicionais => Set<CreditoAdicional>();
    public DbSet<PrevisaoReceita> PrevisoesReceita => Set<PrevisaoReceita>();
    public DbSet<ArrecadacaoReceita> ArrecadacoesReceita => Set<ArrecadacaoReceita>();
    public DbSet<Empenho> Empenhos => Set<Empenho>();
    public DbSet<Liquidacao> Liquidacoes => Set<Liquidacao>();
    public DbSet<Pagamento> Pagamentos => Set<Pagamento>();
    public DbSet<RestosAPagar> RestosAPagar => Set<RestosAPagar>();
    public DbSet<LancamentoContabil> LancamentosContabeis => Set<LancamentoContabil>();
    public DbSet<PartidaContabil> PartidasContabeis => Set<PartidaContabil>();
    public DbSet<ContaBancaria> ContasBancarias => Set<ContaBancaria>();
    public DbSet<MovimentoBancario> MovimentosBancarios => Set<MovimentoBancario>();

    // Fase 2: Licitações e Contratos
    public DbSet<ComissaoLicitacao> ComissoesLicitacao => Set<ComissaoLicitacao>();
    public DbSet<ProcessoLicitatorio> ProcessosLicitatorios => Set<ProcessoLicitatorio>();
    public DbSet<ItemLicitacao> ItensLicitacao => Set<ItemLicitacao>();
    public DbSet<CotacaoPreco> CotacoesPreco => Set<CotacaoPreco>();
    public DbSet<PropostaLicitante> PropostasLicitantes => Set<PropostaLicitante>();
    public DbSet<Contrato> Contratos => Set<Contrato>();
    public DbSet<AditivoContrato> AditivosContrato => Set<AditivoContrato>();
    public DbSet<OrdemFornecimento> OrdensFornecimento => Set<OrdemFornecimento>();
    public DbSet<AtaRegistroPrecos> AtasRegistroPrecos => Set<AtaRegistroPrecos>();

    // Fase 3: Almoxarifado e Patrimônio
    public DbSet<AlmoxarifadoLocal> Almoxarifados => Set<AlmoxarifadoLocal>();
    public DbSet<Material> Materiais => Set<Material>();
    public DbSet<MovimentoEstoque> MovimentosEstoque => Set<MovimentoEstoque>();
    public DbSet<BemPatrimonial> BensPatrimoniais => Set<BemPatrimonial>();
    public DbSet<MovimentacaoPatrimonial> MovimentacoesPatrimoniais => Set<MovimentacaoPatrimonial>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(x => x.Cpf).HasMaxLength(11).IsRequired();
            e.HasIndex(x => x.Cpf).IsUnique();
            e.Property(x => x.NomeCompleto).HasMaxLength(200).IsRequired();
            e.Property(x => x.Cargo).HasMaxLength(120);
            e.Property(x => x.Matricula).HasMaxLength(40);
            e.Property(x => x.Secretaria).HasMaxLength(160);
        });

        builder.Entity<AuditLog>(e =>
        {
            e.ToTable("siafic_audit_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.UserCpf).HasMaxLength(11).IsRequired();
            e.Property(x => x.UserName).HasMaxLength(200);
            e.Property(x => x.EntityName).HasMaxLength(120).IsRequired();
            e.Property(x => x.EntityId).HasMaxLength(120).IsRequired();
            e.Property(x => x.Operation).HasMaxLength(32).IsRequired();
            e.HasIndex(x => x.OccurredAt);
            e.HasIndex(x => x.UserCpf);
            e.HasIndex(x => new { x.EntityName, x.EntityId });
        });

        builder.Entity<AccessHistory>(e =>
        {
            e.ToTable("siafic_access_history");
            e.HasKey(x => x.Id);
            e.Property(x => x.TargetUserCpf).HasMaxLength(11).IsRequired();
            e.Property(x => x.PerformedByCpf).HasMaxLength(11).IsRequired();
            e.Property(x => x.Action).HasMaxLength(40).IsRequired();
            e.HasIndex(x => x.OccurredAt);
        });

        builder.Entity<Entidade>(e =>
        {
            e.ToTable("cad_entidades");
            e.Property(x => x.Codigo).HasMaxLength(20).IsRequired();
            e.Property(x => x.Cnpj).HasMaxLength(14).IsRequired();
            e.HasIndex(x => x.Cnpj).IsUnique();
            e.Property(x => x.RazaoSocial).HasMaxLength(200).IsRequired();
            e.Property(x => x.NomeFantasia).HasMaxLength(200).IsRequired();
            e.Property(x => x.Municipio).HasMaxLength(120).IsRequired();
            e.Property(x => x.Uf).HasMaxLength(2).IsRequired();
        });

        builder.Entity<Orgao>(e =>
        {
            e.ToTable("cad_orgaos");
            e.Property(x => x.Codigo).HasMaxLength(10).IsRequired();
            e.Property(x => x.Nome).HasMaxLength(200).IsRequired();
            e.Property(x => x.Sigla).HasMaxLength(20);
            e.HasIndex(x => new { x.EntidadeId, x.Codigo }).IsUnique();
            e.HasOne(x => x.Entidade).WithMany().HasForeignKey(x => x.EntidadeId);
        });

        builder.Entity<UnidadeOrcamentaria>(e =>
        {
            e.ToTable("cad_unidades_orcamentarias");
            e.Property(x => x.Codigo).HasMaxLength(10).IsRequired();
            e.Property(x => x.Nome).HasMaxLength(200).IsRequired();
            e.Property(x => x.OrdenadorCpf).HasMaxLength(11);
            e.HasIndex(x => new { x.OrgaoId, x.Codigo }).IsUnique();
            e.HasOne(x => x.Orgao).WithMany(o => o.Unidades).HasForeignKey(x => x.OrgaoId);
        });

        builder.Entity<Credor>(e =>
        {
            e.ToTable("cad_credores");
            e.Property(x => x.Documento).HasMaxLength(14).IsRequired();
            e.HasIndex(x => x.Documento).IsUnique();
            e.Property(x => x.RazaoSocial).HasMaxLength(220).IsRequired();
            e.Property(x => x.NomeFantasia).HasMaxLength(220);
            e.Property(x => x.CnaePrincipal).HasMaxLength(20);
            e.Property(x => x.Uf).HasMaxLength(2);
        });

        builder.Entity<FonteRecurso>(e =>
        {
            e.ToTable("cad_fontes_recurso");
            e.Property(x => x.Codigo).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Codigo).IsUnique();
            e.Property(x => x.Descricao).HasMaxLength(220).IsRequired();
        });

        builder.Entity<ClassificacaoFuncional>(e =>
        {
            e.ToTable("cad_classificacoes_funcionais");
            e.Property(x => x.FuncaoCodigo).HasMaxLength(5).IsRequired();
            e.Property(x => x.SubfuncaoCodigo).HasMaxLength(5).IsRequired();
            e.HasIndex(x => new { x.FuncaoCodigo, x.SubfuncaoCodigo }).IsUnique();
        });

        builder.Entity<ProgramaGoverno>(e =>
        {
            e.ToTable("cad_programas_governo");
            e.Property(x => x.Codigo).HasMaxLength(10).IsRequired();
            e.HasIndex(x => new { x.Exercicio, x.Codigo }).IsUnique();
        });

        builder.Entity<AcaoGoverno>(e =>
        {
            e.ToTable("cad_acoes_governo");
            e.Property(x => x.Codigo).HasMaxLength(15).IsRequired();
            e.HasIndex(x => new { x.ProgramaId, x.Codigo }).IsUnique();
            e.HasOne(x => x.Programa).WithMany().HasForeignKey(x => x.ProgramaId);
        });

        builder.Entity<NaturezaDespesa>(e =>
        {
            e.ToTable("cad_naturezas_despesa");
            e.Property(x => x.Codigo).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Codigo).IsUnique();
        });

        builder.Entity<NaturezaReceita>(e =>
        {
            e.ToTable("cad_naturezas_receita");
            e.Property(x => x.Codigo).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Codigo).IsUnique();
        });

        builder.Entity<ContaContabil>(e =>
        {
            e.ToTable("cad_pcasp_contas");
            e.Property(x => x.Codigo).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.Codigo).IsUnique();
            e.Property(x => x.Titulo).HasMaxLength(220).IsRequired();
            e.Property(x => x.Subsistema).HasMaxLength(30);
        });

        // Fase 1: Orçamento e Contabilidade
        builder.Entity<DotacaoOrcamentaria>(e =>
        {
            e.ToTable("orc_dotacoes");
            e.Property(x => x.CodigoReduzido).HasMaxLength(20).IsRequired();
            e.HasIndex(x => new { x.Exercicio, x.CodigoReduzido }).IsUnique();
            e.Property(x => x.ValorInicial).HasPrecision(18, 2);
            e.Property(x => x.ValorSuplementado).HasPrecision(18, 2);
            e.Property(x => x.ValorAnulado).HasPrecision(18, 2);
            e.Property(x => x.ValorEmpenhado).HasPrecision(18, 2);
            e.Ignore(x => x.ValorAtualizado);
            e.Ignore(x => x.SaldoDisponivel);
        });

        builder.Entity<CreditoAdicional>(e =>
        {
            e.ToTable("orc_creditos_adicionais");
            e.Property(x => x.AtoAutorizativo).HasMaxLength(160).IsRequired();
            e.Property(x => x.Valor).HasPrecision(18, 2);
        });

        builder.Entity<PrevisaoReceita>(e =>
        {
            e.ToTable("orc_previsoes_receita");
            e.Property(x => x.ValorPrevisto).HasPrecision(18, 2);
            e.Property(x => x.ValorArrecadado).HasPrecision(18, 2);
        });

        builder.Entity<ArrecadacaoReceita>(e =>
        {
            e.ToTable("cont_arrecadacoes_receita");
            e.Property(x => x.Valor).HasPrecision(18, 2);
            e.Property(x => x.Origem).HasMaxLength(30);
        });

        builder.Entity<Empenho>(e =>
        {
            e.ToTable("cont_empenhos");
            e.HasIndex(x => new { x.Exercicio, x.Numero }).IsUnique();
            e.Property(x => x.ValorOriginal).HasPrecision(18, 2);
            e.Property(x => x.ValorAnulado).HasPrecision(18, 2);
            e.Property(x => x.ValorLiquidado).HasPrecision(18, 2);
            e.Property(x => x.ValorPago).HasPrecision(18, 2);
            e.Ignore(x => x.NumeroFormatado);
            e.Ignore(x => x.ValorLiquido);
            e.Ignore(x => x.SaldoALiquidar);
            e.Ignore(x => x.SaldoAPagar);
        });

        builder.Entity<Liquidacao>(e =>
        {
            e.ToTable("cont_liquidacoes");
            e.Property(x => x.Valor).HasPrecision(18, 2);
            e.Property(x => x.NumeroDocumentoFiscal).HasMaxLength(60);
        });

        builder.Entity<Pagamento>(e =>
        {
            e.ToTable("cont_pagamentos");
            e.Property(x => x.ValorBruto).HasPrecision(18, 2);
            e.Property(x => x.ValorRetencoes).HasPrecision(18, 2);
            e.Ignore(x => x.ValorLiquido);
        });

        builder.Entity<RestosAPagar>(e =>
        {
            e.ToTable("cont_restos_a_pagar");
            e.Property(x => x.ValorInscrito).HasPrecision(18, 2);
            e.Property(x => x.ValorPago).HasPrecision(18, 2);
            e.Property(x => x.ValorCancelado).HasPrecision(18, 2);
        });

        builder.Entity<LancamentoContabil>(e =>
        {
            e.ToTable("cont_lancamentos");
            e.HasIndex(x => x.NumeroControle).IsUnique();
            e.HasIndex(x => x.DataLancamento);
            e.Property(x => x.EventoCodigo).HasMaxLength(60).IsRequired();
            e.Property(x => x.DocumentoSuporte).HasMaxLength(120);
            e.Property(x => x.SistemaIdentificacao).HasMaxLength(160).IsRequired();
        });

        builder.Entity<PartidaContabil>(e =>
        {
            e.ToTable("cont_partidas");
            e.Property(x => x.Valor).HasPrecision(18, 2);
            e.HasOne(x => x.LancamentoContabil)
                .WithMany(l => l.Partidas)
                .HasForeignKey(x => x.LancamentoContabilId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ContaBancaria>(e =>
        {
            e.ToTable("tes_contas_bancarias");
            e.Property(x => x.CodigoBanco).HasMaxLength(10).IsRequired();
            e.Property(x => x.NomeBanco).HasMaxLength(120).IsRequired();
            e.Property(x => x.Agencia).HasMaxLength(20).IsRequired();
            e.Property(x => x.NumeroConta).HasMaxLength(30).IsRequired();
            e.Property(x => x.SaldoInicial).HasPrecision(18, 2);
            e.Property(x => x.SaldoAtual).HasPrecision(18, 2);
        });

        builder.Entity<MovimentoBancario>(e =>
        {
            e.ToTable("tes_movimentos_bancarios");
            e.Property(x => x.Tipo).HasMaxLength(1).IsRequired();
            e.Property(x => x.Valor).HasPrecision(18, 2);
            e.Property(x => x.FitIdOfx).HasMaxLength(80);
            e.HasIndex(x => new { x.ContaBancariaId, x.FitIdOfx });
        });

        // Fase 2: Licitações e Contratos
        builder.Entity<ComissaoLicitacao>(e =>
        {
            e.ToTable("lic_comissoes");
            e.Property(x => x.Nome).HasMaxLength(180).IsRequired();
            e.Property(x => x.PortariaNumero).HasMaxLength(60).IsRequired();
        });

        builder.Entity<ProcessoLicitatorio>(e =>
        {
            e.ToTable("lic_processos");
            e.Property(x => x.NumeroProcesso).HasMaxLength(40).IsRequired();
            e.HasIndex(x => new { x.Exercicio, x.NumeroProcesso }).IsUnique();
            e.Property(x => x.ValorEstimadoTotal).HasPrecision(18, 2);
            e.Property(x => x.ValorHomologadoTotal).HasPrecision(18, 2);
            e.Property(x => x.ValorContratadoTotal).HasPrecision(18, 2);
            e.Ignore(x => x.SaldoAContratar);
        });

        builder.Entity<ItemLicitacao>(e =>
        {
            e.ToTable("lic_itens");
            e.Property(x => x.Unidade).HasMaxLength(30).IsRequired();
            e.Property(x => x.Quantidade).HasPrecision(18, 3);
            e.Property(x => x.PrecoMedioEstimado).HasPrecision(18, 2);
            e.Ignore(x => x.ValorTotalEstimado);
        });

        builder.Entity<CotacaoPreco>(e =>
        {
            e.ToTable("lic_cotacoes");
            e.Property(x => x.ValorUnitario).HasPrecision(18, 2);
        });

        builder.Entity<PropostaLicitante>(e =>
        {
            e.ToTable("lic_propostas");
            e.Property(x => x.ValorGlobalOfertado).HasPrecision(18, 2);
        });

        builder.Entity<Contrato>(e =>
        {
            e.ToTable("lic_contratos");
            e.Property(x => x.NumeroContrato).HasMaxLength(40).IsRequired();
            e.HasIndex(x => new { x.Exercicio, x.NumeroContrato }).IsUnique();
            e.Property(x => x.ValorOriginal).HasPrecision(18, 2);
            e.Property(x => x.ValorAditivos).HasPrecision(18, 2);
            e.Property(x => x.ValorEmpenhado).HasPrecision(18, 2);
            e.Property(x => x.ValorOrdenado).HasPrecision(18, 2);
            e.Ignore(x => x.ValorAtualizado);
            e.Ignore(x => x.SaldoAEmpenhar);
            e.Ignore(x => x.SaldoAOrdenar);
        });

        builder.Entity<AditivoContrato>(e =>
        {
            e.ToTable("lic_aditivos");
            e.Property(x => x.ValorDelta).HasPrecision(18, 2);
        });

        builder.Entity<OrdemFornecimento>(e =>
        {
            e.ToTable("lic_ordens_fornecimento");
            e.Property(x => x.Valor).HasPrecision(18, 2);
        });

        builder.Entity<AtaRegistroPrecos>(e =>
        {
            e.ToTable("lic_atas_rp");
            e.Property(x => x.NumeroAta).HasMaxLength(40).IsRequired();
            e.HasIndex(x => new { x.Exercicio, x.NumeroAta }).IsUnique();
            e.Property(x => x.ValorRegistrado).HasPrecision(18, 2);
            e.Property(x => x.ValorUtilizado).HasPrecision(18, 2);
            e.Ignore(x => x.SaldoAta);
        });

        // Fase 3: Almoxarifado e Patrimônio
        builder.Entity<AlmoxarifadoLocal>(e =>
        {
            e.ToTable("alm_locais");
            e.Property(x => x.Codigo).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Codigo).IsUnique();
        });

        builder.Entity<Material>(e =>
        {
            e.ToTable("alm_materiais");
            e.Property(x => x.Codigo).HasMaxLength(30).IsRequired();
            e.HasIndex(x => new { x.AlmoxarifadoId, x.Codigo }).IsUnique();
            e.Property(x => x.EstoqueMinimo).HasPrecision(18, 3);
            e.Property(x => x.EstoqueMaximo).HasPrecision(18, 3);
            e.Property(x => x.QuantidadeAtual).HasPrecision(18, 3);
            e.Property(x => x.CustoMedioPonderado).HasPrecision(18, 4);
            e.Ignore(x => x.ValorTotalEstoque);
            e.Ignore(x => x.AbaixoDoMinimo);
        });

        builder.Entity<MovimentoEstoque>(e =>
        {
            e.ToTable("alm_movimentos");
            e.Property(x => x.Quantidade).HasPrecision(18, 3);
            e.Property(x => x.ValorUnitario).HasPrecision(18, 4);
            e.Ignore(x => x.ValorTotal);
        });

        builder.Entity<BemPatrimonial>(e =>
        {
            e.ToTable("pat_bens");
            e.Property(x => x.NumeroTombamento).HasMaxLength(40).IsRequired();
            e.HasIndex(x => x.NumeroTombamento).IsUnique();
            e.Property(x => x.ValorAquisicao).HasPrecision(18, 2);
            e.Property(x => x.ValorResidual).HasPrecision(18, 2);
            e.Property(x => x.DepreciacaoAcumulada).HasPrecision(18, 2);
            e.Property(x => x.ImpairmentAcumulado).HasPrecision(18, 2);
            e.Ignore(x => x.ValorLiquidoContabil);
        });

        builder.Entity<MovimentacaoPatrimonial>(e =>
        {
            e.ToTable("pat_movimentacoes");
            e.Property(x => x.Tipo).HasMaxLength(30).IsRequired();
            e.Property(x => x.Valor).HasPrecision(18, 2);
        });
    }
}
