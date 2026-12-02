using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Vortex.Gov.Almoxarifado.Domain;
using Vortex.Gov.Cadastros.Domain;
using Vortex.Gov.Contabilidade.Domain;
using Vortex.Gov.Identity.Domain;
using Vortex.Gov.Licitacoes.Domain;
using Vortex.Gov.Patrimonio.Domain;
using Vortex.Gov.SharedKernel.Pagination;

namespace Vortex.Gov.Persistence.Seed;

public static class DatabaseSeeder
{
    public const string DemoPassword = "Vortex@2026";

    public static async Task SeedAsync(
        GovDbContext db,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        CancellationToken ct = default)
    {
        await SeedRolesAsync(roleManager);
        await SeedUsersAsync(db, userManager, ct);
        await SeedCadastrosAsync(db, ct);
        await SeedOrcamentoEContabilidadeAsync(db, ct);
        await SeedLicitacoesAsync(db, ct);
        await SeedAlmoxarifadoEPatrimonioAsync(db, ct);
    }

    private static async Task SeedRolesAsync(RoleManager<ApplicationRole> roleManager)
    {
        foreach (var (name, desc) in GovRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(name))
            {
                await roleManager.CreateAsync(new ApplicationRole
                {
                    Name = name,
                    Descricao = desc
                });
            }
        }
    }

    private static async Task SeedUsersAsync(
        GovDbContext db,
        UserManager<ApplicationUser> userManager,
        CancellationToken ct)
    {
        // CPFs matematicamente válidos apenas para demonstração
        var demoUsers = new (string Cpf, string Nome, string Email, string Cargo, string Secretaria, string[] Roles)[]
        {
            ("52998224725", "Administrador Vortex", "admin@pacajus.demo.gov.br", "Administrador de TI", "Secretaria de Administração e Finanças", [GovRoles.Admin]),
            ("11144477735", "Ana Paula Contadora", "contabilidade@pacajus.demo.gov.br", "Contadora Municipal", "Secretaria de Administração e Finanças", [GovRoles.Contador]),
            ("39053344705", "Carlos Eduardo Pregoeiro", "licitacao@pacajus.demo.gov.br", "Agente de Contratação", "Comissão de Licitação", [GovRoles.Pregoeiro]),
            ("15350946056", "Marcos Vinícius Almoxarife", "almoxarifado@pacajus.demo.gov.br", "Chefe de Almoxarifado", "Secretaria de Administração e Finanças", [GovRoles.Almoxarife]),
            ("71428793860", "Fernanda Lima Patrimônio", "patrimonio@pacajus.demo.gov.br", "Coordenadora de Patrimônio", "Secretaria de Administração e Finanças", [GovRoles.Patrimonio]),
            ("04579134010", "Roberto Alves Controle Interno", "controle@pacajus.demo.gov.br", "Controlador Geral", "Controladoria Geral do Município", [GovRoles.ControleInterno]),
            ("86288366757", "Wallison Rodrigues (Demo)", "ordenador@pacajus.demo.gov.br", "Secretário / Ordenador de Despesas", "Secretaria de Administração e Finanças", [GovRoles.OrdenadorDespesa])
        };

        foreach (var u in demoUsers)
        {
            var existing = await userManager.Users.FirstOrDefaultAsync(x => x.Cpf == u.Cpf, ct);
            if (existing is not null) continue;

            var user = new ApplicationUser
            {
                UserName = u.Cpf,
                Cpf = u.Cpf,
                NomeCompleto = u.Nome,
                Email = u.Email,
                EmailConfirmed = true,
                Cargo = u.Cargo,
                Secretaria = u.Secretaria,
                Ativo = true
            };

            var createResult = await userManager.CreateAsync(user, DemoPassword);
            if (createResult.Succeeded)
            {
                await userManager.AddToRolesAsync(user, u.Roles);
                db.AccessHistories.Add(new AccessHistory
                {
                    TargetUserId = user.Id,
                    TargetUserCpf = user.Cpf,
                    Action = "GRANTED",
                    Details = $"Usuário inicial de demonstração criado com perfis: {string.Join(", ", u.Roles)}",
                    PerformedByCpf = "00000000000"
                });
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedCadastrosAsync(GovDbContext db, CancellationToken ct)
    {
        if (await db.Entidades.AnyAsync(ct)) return;

        var entidade = new Entidade
        {
            Codigo = "01",
            RazaoSocial = "PREFEITURA MUNICIPAL DE PACAJUS",
            NomeFantasia = "Prefeitura de Pacajus/CE (Ambiente de Demonstração)",
            Cnpj = "07384407000109",
            Municipio = "Pacajus",
            Uf = "CE",
            Endereco = "Rua Guarany, nº 600 - Centro/Altos",
            Cep = "62870-000",
            CodigoIbge = "2309607",
            ExercicioAtual = 2026
        };
        db.Entidades.Add(entidade);

        var orgaoAdmin = new Orgao { Entidade = entidade, Codigo = "17", Nome = "Secretaria Municipal de Administração e Finanças", Sigla = "SEAF" };
        var orgaoEduc = new Orgao { Entidade = entidade, Codigo = "06", Nome = "Secretaria Municipal de Educação", Sigla = "SME" };
        var orgaoSaude = new Orgao { Entidade = entidade, Codigo = "07", Nome = "Secretaria Municipal de Saúde", Sigla = "SMS" };
        var orgaoObras = new Orgao { Entidade = entidade, Codigo = "09", Nome = "Secretaria Municipal de Infraestrutura e Obras", Sigla = "SEINFRA" };
        db.Orgaos.AddRange(orgaoAdmin, orgaoEduc, orgaoSaude, orgaoObras);

        db.UnidadesOrcamentarias.AddRange(
            new UnidadeOrcamentaria { Orgao = orgaoAdmin, Codigo = "1701", Nome = "Secretaria de Administração e Finanças", OrdenadorNome = "Wallison Rodrigues (Demo)" },
            new UnidadeOrcamentaria { Orgao = orgaoEduc, Codigo = "0601", Nome = "Fundo Municipal de Educação", OrdenadorNome = "Ordenador Educação (Demo)" },
            new UnidadeOrcamentaria { Orgao = orgaoSaude, Codigo = "0701", Nome = "Fundo Municipal de Saúde", OrdenadorNome = "Ordenador Saúde (Demo)" },
            new UnidadeOrcamentaria { Orgao = orgaoObras, Codigo = "0901", Nome = "Departamento de Obras e Urbanismo", OrdenadorNome = "Ordenador Obras (Demo)" }
        );

        db.FontesRecurso.AddRange(
            new FonteRecurso { Codigo = "15000000", Descricao = "Recursos não Vinculados de Impostos" },
            new FonteRecurso { Codigo = "15001001", Descricao = "Recursos de Impostos - MDE (Educação 25%)", VinculadoEducacao = true },
            new FonteRecurso { Codigo = "15001002", Descricao = "Recursos de Impostos - ASPS (Saúde 15%)", VinculadoSaude = true },
            new FonteRecurso { Codigo = "15400000", Descricao = "Transferências do FUNDEB - Impostos", VinculadoEducacao = true },
            new FonteRecurso { Codigo = "16000000", Descricao = "Transferências Fundo a Fundo do SUS", VinculadoSaude = true },
            new FonteRecurso { Codigo = "17000000", Descricao = "Outras Transferências de Convênios da União" }
        );

        db.ClassificacoesFuncionais.AddRange(
            new ClassificacaoFuncional { FuncaoCodigo = "04", FuncaoNome = "Administração", SubfuncaoCodigo = "122", SubfuncaoNome = "Administração Geral" },
            new ClassificacaoFuncional { FuncaoCodigo = "12", FuncaoNome = "Educação", SubfuncaoCodigo = "361", SubfuncaoNome = "Ensino Fundamental" },
            new ClassificacaoFuncional { FuncaoCodigo = "10", FuncaoNome = "Saúde", SubfuncaoCodigo = "301", SubfuncaoNome = "Atenção Básica" },
            new ClassificacaoFuncional { FuncaoCodigo = "15", FuncaoNome = "Urbanismo", SubfuncaoCodigo = "451", SubfuncaoNome = "Infraestrutura Urbana" }
        );

        var progAdmin = new ProgramaGoverno { Exercicio = 2026, Codigo = "0002", Nome = "Gestão Administrativa e Modernização", Objetivo = "Modernizar a gestão fiscal, administrativa e a transparência municipal" };
        var progEduc = new ProgramaGoverno { Exercicio = 2026, Codigo = "0010", Nome = "Educação Básica de Qualidade", Objetivo = "Manutenção e melhoria da rede municipal de ensino" };
        var progSaude = new ProgramaGoverno { Exercicio = 2026, Codigo = "0020", Nome = "Saúde Mais Perto do Cidadão", Objetivo = "Atenção básica e fornecimento de medicamentos" };
        db.ProgramasGoverno.AddRange(progAdmin, progEduc, progSaude);

        db.AcoesGoverno.AddRange(
            new AcaoGoverno { Programa = progAdmin, Codigo = "2.087", Tipo = "Atividade", Nome = "Gestão Administrativa da Secretaria de Administração e Finanças" },
            new AcaoGoverno { Programa = progEduc, Codigo = "2.031", Tipo = "Atividade", Nome = "Manutenção do Ensino Fundamental" },
            new AcaoGoverno { Programa = progSaude, Codigo = "2.045", Tipo = "Atividade", Nome = "Manutenção das Unidades Básicas de Saúde" }
        );

        db.NaturezasDespesa.AddRange(
            new NaturezaDespesa { Codigo = "3.1.90.11.00", Descricao = "Vencimentos e Vantagens Fixas - Pessoal Civil" },
            new NaturezaDespesa { Codigo = "3.3.90.14.00", Descricao = "Diárias - Civil" },
            new NaturezaDespesa { Codigo = "3.3.90.30.00", Descricao = "Material de Consumo" },
            new NaturezaDespesa { Codigo = "3.3.90.39.00", Descricao = "Outros Serviços de Terceiros - Pessoa Jurídica" },
            new NaturezaDespesa { Codigo = "3.3.90.40.11", Descricao = "Suporte de Infraestrutura de TIC / Licenças de Software" },
            new NaturezaDespesa { Codigo = "4.4.90.51.00", Descricao = "Obras e Instalações" },
            new NaturezaDespesa { Codigo = "4.4.90.52.00", Descricao = "Equipamentos e Material Permanente" }
        );

        db.NaturezasReceita.AddRange(
            new NaturezaReceita { Codigo = "1.1.1.2.50.0.1", Descricao = "Imposto sobre a Propriedade Predial e Territorial Urbana - IPTU" },
            new NaturezaReceita { Codigo = "1.1.1.4.51.1.1", Descricao = "Imposto sobre Serviços de Qualquer Natureza - ISS" },
            new NaturezaReceita { Codigo = "1.7.1.1.51.1.1", Descricao = "Cota-Parte do Fundo de Participação dos Municípios - FPM" },
            new NaturezaReceita { Codigo = "1.7.2.1.50.0.1", Descricao = "Cota-Parte do ICMS" },
            new NaturezaReceita { Codigo = "1.7.5.1.50.0.1", Descricao = "Transferências de Recursos do FUNDEB" }
        );

        // PCASP simplificado (contas sintéticas e analíticas)
        db.ContasContabeis.AddRange(
            new ContaContabil { Codigo = "1.0.0.0.0.00.00", Titulo = "ATIVO", Classe = 1, NaturezaSaldo = NaturezaSaldoConta.Devedora, Analitica = false, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "1.1.1.1.1.01.00", Titulo = "Caixa e Equivalentes de Caixa - Bancos Conta Movimento", Classe = 1, NaturezaSaldo = NaturezaSaldoConta.Devedora, Analitica = true, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "1.1.5.6.1.01.00", Titulo = "Almoxarifado - Materiais de Consumo em Estoque", Classe = 1, NaturezaSaldo = NaturezaSaldoConta.Devedora, Analitica = true, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "1.2.3.1.1.01.00", Titulo = "Bens Móveis - Máquinas, Aparelhos e Equipamentos", Classe = 1, NaturezaSaldo = NaturezaSaldoConta.Devedora, Analitica = true, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "1.2.3.8.1.01.00", Titulo = "(-) Depreciação Acumulada de Bens Móveis", Classe = 1, NaturezaSaldo = NaturezaSaldoConta.Credora, Analitica = true, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "2.0.0.0.0.00.00", Titulo = "PASSIVO E PATRIMÔNIO LÍQUIDO", Classe = 2, NaturezaSaldo = NaturezaSaldoConta.Credora, Analitica = false, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "2.1.3.1.1.01.00", Titulo = "Fornecedores e Contas a Pagar a Curto Prazo", Classe = 2, NaturezaSaldo = NaturezaSaldoConta.Credora, Analitica = true, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "2.1.8.8.1.01.00", Titulo = "Consignações e Retenções Tributárias a Recolher", Classe = 2, NaturezaSaldo = NaturezaSaldoConta.Credora, Analitica = true, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "3.0.0.0.0.00.00", Titulo = "VARIAÇÃO PATRIMONIAL DIMINUTIVA (VPD)", Classe = 3, NaturezaSaldo = NaturezaSaldoConta.Devedora, Analitica = false, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "3.3.1.1.1.01.00", Titulo = "Consumo de Material", Classe = 3, NaturezaSaldo = NaturezaSaldoConta.Devedora, Analitica = true, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "3.3.2.3.1.01.00", Titulo = "Serviços de Tecnologia da Informação e Comunicação", Classe = 3, NaturezaSaldo = NaturezaSaldoConta.Devedora, Analitica = true, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "3.3.3.1.1.01.00", Titulo = "Depreciação de Bens Móveis", Classe = 3, NaturezaSaldo = NaturezaSaldoConta.Devedora, Analitica = true, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "4.0.0.0.0.00.00", Titulo = "VARIAÇÃO PATRIMONIAL AUMENTATIVA (VPA)", Classe = 4, NaturezaSaldo = NaturezaSaldoConta.Credora, Analitica = false, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "4.1.1.2.1.01.00", Titulo = "Receita Tributária - Impostos Municipais", Classe = 4, NaturezaSaldo = NaturezaSaldoConta.Credora, Analitica = true, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "4.5.2.1.1.01.00", Titulo = "Transferências Intergovernamentais da União/Estado", Classe = 4, NaturezaSaldo = NaturezaSaldoConta.Credora, Analitica = true, Subsistema = "Patrimonial" },
            new ContaContabil { Codigo = "5.2.2.1.1.01.00", Titulo = "Crédito Inicial Aprovado na LOA", Classe = 5, NaturezaSaldo = NaturezaSaldoConta.Devedora, Analitica = true, Subsistema = "Orcamentario" },
            new ContaContabil { Codigo = "6.2.2.1.1.00.00", Titulo = "Crédito Disponível", Classe = 6, NaturezaSaldo = NaturezaSaldoConta.Credora, Analitica = true, Subsistema = "Orcamentario" },
            new ContaContabil { Codigo = "6.2.2.1.3.01.00", Titulo = "Crédito Empenhado a Liquidar", Classe = 6, NaturezaSaldo = NaturezaSaldoConta.Credora, Analitica = true, Subsistema = "Orcamentario" },
            new ContaContabil { Codigo = "6.2.2.1.3.03.00", Titulo = "Crédito Empenhado Liquidado a Pagar", Classe = 6, NaturezaSaldo = NaturezaSaldoConta.Credora, Analitica = true, Subsistema = "Orcamentario" },
            new ContaContabil { Codigo = "6.2.2.1.3.04.00", Titulo = "Crédito Empenhado Pago", Classe = 6, NaturezaSaldo = NaturezaSaldoConta.Credora, Analitica = true, Subsistema = "Orcamentario" },
            new ContaContabil { Codigo = "7.2.1.1.1.01.00", Titulo = "Controle da Disponibilidade de Recursos", Classe = 7, NaturezaSaldo = NaturezaSaldoConta.Devedora, Analitica = true, Subsistema = "Controle" },
            new ContaContabil { Codigo = "8.2.1.1.1.01.00", Titulo = "Disponibilidade por Destinação de Recursos (DDR)", Classe = 8, NaturezaSaldo = NaturezaSaldoConta.Credora, Analitica = true, Subsistema = "Controle" }
        );

        db.Credores.AddRange(
            new Credor
            {
                TipoPessoa = TipoPessoa.Juridica,
                Documento = "11222333000181",
                RazaoSocial = "VORTEX TECNOLOGIA E SISTEMAS PUBLICOS LTDA",
                NomeFantasia = "Vortex Tecnologia",
                Porte = PorteEmpresa.Epp,
                CnaePrincipal = "6201-5/01",
                Email = "contato@vortex.demo.com.br",
                Municipio = "Fortaleza",
                Uf = "CE",
                NumeroCrc = "CRC-2026-0001",
                ValidadeCrc = new DateOnly(2027, 12, 31)
            },
            new Credor
            {
                TipoPessoa = TipoPessoa.Juridica,
                Documento = "45997418000153",
                RazaoSocial = "DISTRIBUIDORA NORDESTE DE SUPRIMENTOS LTDA",
                NomeFantasia = "Nordeste Suprimentos",
                Porte = PorteEmpresa.Me,
                CnaePrincipal = "4647-8/01",
                Email = "vendas@nordestesuprimentos.demo.com.br",
                Municipio = "Pacajus",
                Uf = "CE",
                NumeroCrc = "CRC-2026-0002",
                ValidadeCrc = new DateOnly(2027, 6, 30)
            },
            new Credor
            {
                TipoPessoa = TipoPessoa.Juridica,
                Documento = "60701190000104",
                RazaoSocial = "EQUIPAMENTOS HOSPITALARES E ESCOLARES CEARA S/A",
                NomeFantasia = "Ceará Equipamentos",
                Porte = PorteEmpresa.Demais,
                CnaePrincipal = "4664-8/00",
                Email = "licitacoes@cearaequip.demo.com.br",
                Municipio = "Fortaleza",
                Uf = "CE",
                NumeroCrc = "CRC-2026-0003",
                ValidadeCrc = new DateOnly(2027, 3, 15)
            },
            new Credor
            {
                TipoPessoa = TipoPessoa.Fisica,
                Documento = "52998224725",
                RazaoSocial = "JOAO PAULO CONSULTOR TECNICO (PESSOA FISICA)",
                Porte = PorteEmpresa.NaoAplicavel,
                Email = "consultor@demo.com.br",
                Municipio = "Pacajus",
                Uf = "CE"
            }
        );

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedOrcamentoEContabilidadeAsync(GovDbContext db, CancellationToken ct)
    {
        if (await db.DotacoesOrcamentarias.AnyAsync(ct)) return;

        var uoAdmin = await db.UnidadesOrcamentarias.FirstAsync(u => u.Codigo == "1701", ct);
        var uoEduc = await db.UnidadesOrcamentarias.FirstAsync(u => u.Codigo == "0601", ct);
        var uoSaude = await db.UnidadesOrcamentarias.FirstAsync(u => u.Codigo == "0701", ct);

        var cfAdmin = await db.ClassificacoesFuncionais.FirstAsync(c => c.FuncaoCodigo == "04", ct);
        var cfEduc = await db.ClassificacoesFuncionais.FirstAsync(c => c.FuncaoCodigo == "12", ct);
        var cfSaude = await db.ClassificacoesFuncionais.FirstAsync(c => c.FuncaoCodigo == "10", ct);

        var acaoAdmin = await db.AcoesGoverno.FirstAsync(a => a.Codigo == "2.087", ct);
        var acaoEduc = await db.AcoesGoverno.FirstAsync(a => a.Codigo == "2.031", ct);
        var acaoSaude = await db.AcoesGoverno.FirstAsync(a => a.Codigo == "2.045", ct);

        var natTic = await db.NaturezasDespesa.FirstAsync(n => n.Codigo == "3.3.90.40.11", ct);
        var natConsumo = await db.NaturezasDespesa.FirstAsync(n => n.Codigo == "3.3.90.30.00", ct);
        var natPerm = await db.NaturezasDespesa.FirstAsync(n => n.Codigo == "4.4.90.52.00", ct);

        var fonteLivre = await db.FontesRecurso.FirstAsync(f => f.Codigo == "15000000", ct);
        var fonteFundeb = await db.FontesRecurso.FirstAsync(f => f.Codigo == "15400000", ct);
        var fonteSus = await db.FontesRecurso.FirstAsync(f => f.Codigo == "16000000", ct);

        // Dotação 0001: exatamente a dotação do DFD/TR do PE 057/2026!
        var dotTic = new DotacaoOrcamentaria
        {
            Exercicio = 2026,
            CodigoReduzido = "0001",
            UnidadeOrcamentariaId = uoAdmin.Id,
            ClassificacaoFuncionalId = cfAdmin.Id,
            AcaoGovernoId = acaoAdmin.Id,
            NaturezaDespesaId = natTic.Id,
            FonteRecursoId = fonteLivre.Id,
            ValorInicial = 350_000.00m
        };
        var dotConsumo = new DotacaoOrcamentaria
        {
            Exercicio = 2026,
            CodigoReduzido = "0002",
            UnidadeOrcamentariaId = uoAdmin.Id,
            ClassificacaoFuncionalId = cfAdmin.Id,
            AcaoGovernoId = acaoAdmin.Id,
            NaturezaDespesaId = natConsumo.Id,
            FonteRecursoId = fonteLivre.Id,
            ValorInicial = 280_000.00m
        };
        var dotEduc = new DotacaoOrcamentaria
        {
            Exercicio = 2026,
            CodigoReduzido = "0003",
            UnidadeOrcamentariaId = uoEduc.Id,
            ClassificacaoFuncionalId = cfEduc.Id,
            AcaoGovernoId = acaoEduc.Id,
            NaturezaDespesaId = natPerm.Id,
            FonteRecursoId = fonteFundeb.Id,
            ValorInicial = 620_000.00m
        };
        var dotSaude = new DotacaoOrcamentaria
        {
            Exercicio = 2026,
            CodigoReduzido = "0004",
            UnidadeOrcamentariaId = uoSaude.Id,
            ClassificacaoFuncionalId = cfSaude.Id,
            AcaoGovernoId = acaoSaude.Id,
            NaturezaDespesaId = natConsumo.Id,
            FonteRecursoId = fonteSus.Id,
            ValorInicial = 540_000.00m
        };
        db.DotacoesOrcamentarias.AddRange(dotTic, dotConsumo, dotEduc, dotSaude);

        // Previsões de Receita LOA 2026
        var recIptu = await db.NaturezasReceita.FirstAsync(r => r.Codigo == "1.1.1.2.50.0.1", ct);
        var recIss = await db.NaturezasReceita.FirstAsync(r => r.Codigo == "1.1.1.4.51.1.1", ct);
        var recFpm = await db.NaturezasReceita.FirstAsync(r => r.Codigo == "1.7.1.1.51.1.1", ct);

        db.PrevisoesReceita.AddRange(
            new PrevisaoReceita { Exercicio = 2026, NaturezaReceitaId = recIptu.Id, FonteRecursoId = fonteLivre.Id, ValorPrevisto = 4_200_000.00m, ValorArrecadado = 850_000.00m },
            new PrevisaoReceita { Exercicio = 2026, NaturezaReceitaId = recIss.Id, FonteRecursoId = fonteLivre.Id, ValorPrevisto = 3_600_000.00m, ValorArrecadado = 610_000.00m },
            new PrevisaoReceita { Exercicio = 2026, NaturezaReceitaId = recFpm.Id, FonteRecursoId = fonteLivre.Id, ValorPrevisto = 28_500_000.00m, ValorArrecadado = 4_920_000.00m }
        );

        // Contas Bancárias
        var contaBb = new ContaBancaria
        {
            CodigoBanco = "001",
            NomeBanco = "Banco do Brasil S/A",
            Agencia = "1290-4",
            NumeroConta = "28410-6",
            Descricao = "PM Pacajus — Movimento Geral / FPM",
            FonteRecursoId = fonteLivre.Id,
            SaldoInicial = 1_450_000.00m,
            SaldoAtual = 1_450_000.00m
        };
        var contaCaixa = new ContaBancaria
        {
            CodigoBanco = "104",
            NomeBanco = "Caixa Econômica Federal",
            Agencia = "0912",
            NumeroConta = "006.00001420-8",
            Descricao = "PM Pacajus — FUNDEB Educação",
            FonteRecursoId = fonteFundeb.Id,
            SaldoInicial = 820_000.00m,
            SaldoAtual = 820_000.00m
        };
        db.ContasBancarias.AddRange(contaBb, contaCaixa);

        // Lançamento contábil inicial de abertura da LOA (Partidas Dobradas)
        var cCreditoInicial = await db.ContasContabeis.FirstAsync(c => c.Codigo == "5.2.2.1.1.01.00", ct);
        var cCreditoDisp = await db.ContasContabeis.FirstAsync(c => c.Codigo == "6.2.2.1.1.00.00", ct);
        var totalLoa = dotTic.ValorInicial + dotConsumo.ValorInicial + dotEduc.ValorInicial + dotSaude.ValorInicial;

        db.LancamentosContabeis.Add(new LancamentoContabil
        {
            Exercicio = 2026,
            NumeroControle = 2026000001,
            DataLancamento = new DateOnly(2026, 1, 2),
            EventoCodigo = "LOA_ABERTURA",
            Historico = "Abertura do Orçamento Geral do Município de Pacajus — LOA 2026",
            DocumentoSuporte = "LOA-2026",
            SistemaIdentificacao = SistemaInfo.RodapeSiafic,
            Partidas =
            [
                new PartidaContabil { ContaContabilId = cCreditoInicial.Id, Natureza = NaturezaPartida.Debito, Valor = totalLoa },
                new PartidaContabil { ContaContabilId = cCreditoDisp.Id, Natureza = NaturezaPartida.Credito, Valor = totalLoa }
            ]
        });

        // Despesas iniciais de demonstração para o Portal da Transparência (1 PJ + 1 PF para evidenciar LGPD)
        var credorSuprimentos = await db.Credores.FirstAsync(c => c.Documento == "45997418000153", ct);
        var credorPf = await db.Credores.FirstAsync(c => c.TipoPessoa == TipoPessoa.Fisica, ct);

        dotConsumo.ValorEmpenhado += 18_450.00m;
        dotTic.ValorEmpenhado += 3_200.00m;

        db.Empenhos.AddRange(
            new Empenho
            {
                Exercicio = 2026,
                Numero = 1,
                DataEmpenho = new DateOnly(2026, 11, 10),
                Tipo = TipoEmpenho.Ordinario,
                Status = StatusEmpenho.Pago,
                Dotacao = dotConsumo,
                CredorId = credorSuprimentos.Id,
                ValorOriginal = 18_450.00m,
                ValorLiquidado = 18_450.00m,
                ValorPago = 18_450.00m,
                Historico = "Aquisição de materiais de expediente e papel A4 para secretarias municipais",
                NumeroProcessoLicitatorio = "PE 041/2026",
                ModalidadeLicitacao = "Pregão Eletrônico"
            },
            new Empenho
            {
                Exercicio = 2026,
                Numero = 2,
                DataEmpenho = new DateOnly(2026, 11, 18),
                Tipo = TipoEmpenho.Ordinario,
                Status = StatusEmpenho.Liquidado,
                Dotacao = dotTic,
                CredorId = credorPf.Id,
                ValorOriginal = 3_200.00m,
                ValorLiquidado = 3_200.00m,
                ValorPago = 0m,
                Historico = "Consultoria técnica em acessibilidade eMAG e adequação LGPD",
                NumeroProcessoLicitatorio = "DL 012/2026",
                ModalidadeLicitacao = "Dispensa"
            }
        );

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedLicitacoesAsync(GovDbContext db, CancellationToken ct)
    {
        if (await db.ProcessosLicitatorios.AnyAsync(ct)) return;

        var dotTic = await db.DotacoesOrcamentarias.FirstAsync(d => d.CodigoReduzido == "0001", ct);
        var credorVortex = await db.Credores.FirstAsync(c => c.Documento == "11222333000181", ct); // EPP
        var credorGrande = await db.Credores.FirstAsync(c => c.Documento == "60701190000104", ct); // Demais

        var comissao = new ComissaoLicitacao
        {
            Nome = "Comissão de Contratação — SEAF Pacajus",
            PortariaNumero = "Portaria nº 266/2026",
            PresidenteOuPregoeiro = "Léa Mécia Moura Lourenço",
            EquipeApoio = "Vanessa Alves Silva Soares; Mário Roberto Gomes dos Santos",
            VigenciaInicio = new DateOnly(2026, 1, 1),
            VigenciaFim = new DateOnly(2026, 12, 31)
        };
        db.ComissoesLicitacao.Add(comissao);

        var processo = new ProcessoLicitatorio
        {
            Exercicio = 2026,
            NumeroProcesso = "PE 057/2026",
            Modalidade = ModalidadeLicitacao.PregaoEletronico,
            Status = StatusProcessoLicitatorio.EmJulgamento,
            Objeto = "Contratação de licença de uso de sistema informatizado integrado (Contabilidade, Licitação, Almoxarifado, Patrimônio e Portal da Transparência) — Lote Único",
            DataAbertura = new DateOnly(2026, 12, 17),
            Comissao = comissao,
            DotacaoId = dotTic.Id,
            ValorEstimadoTotal = 120_030.24m,
            Itens =
            [
                new ItemLicitacao { NumeroItem = 1, Descricao = "Licença de uso de Software de Almoxarifado", Unidade = "Mês", Quantidade = 12, PrecoMedioEstimado = 1200.08m },
                new ItemLicitacao { NumeroItem = 2, Descricao = "Licença de uso de Software de Contabilidade (SIAFIC)", Unidade = "Mês", Quantidade = 12, PrecoMedioEstimado = 4375.00m },
                new ItemLicitacao { NumeroItem = 3, Descricao = "Licença de uso de Software de Licitações e Contratos", Unidade = "Mês", Quantidade = 12, PrecoMedioEstimado = 1443.33m },
                new ItemLicitacao { NumeroItem = 4, Descricao = "Licença de uso de Software de Patrimônio", Unidade = "Mês", Quantidade = 12, PrecoMedioEstimado = 1473.44m },
                new ItemLicitacao { NumeroItem = 5, Descricao = "Licença de uso de Software de Portal da Transparência", Unidade = "Mês", Quantidade = 12, PrecoMedioEstimado = 1510.67m }
            ],
            Propostas =
            [
                // Empresa normal com R$ 110.000,00 e Vortex (EPP) com R$ 114.500,00 (4,09% acima => empate ficto ME/EPP!)
                new PropostaLicitante { CredorId = credorGrande.Id, ValorGlobalOfertado = 110_000.00m, DataProposta = new DateOnly(2026, 12, 17) },
                new PropostaLicitante { CredorId = credorVortex.Id, ValorGlobalOfertado = 114_500.00m, DataProposta = new DateOnly(2026, 12, 17) }
            ]
        };

        db.ProcessosLicitatorios.Add(processo);
        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedAlmoxarifadoEPatrimonioAsync(GovDbContext db, CancellationToken ct)
    {
        if (!await db.Almoxarifados.AnyAsync(ct))
        {
            var almCentral = new AlmoxarifadoLocal { Codigo = "ALM-01", Nome = "Almoxarifado Central — SEAF", Responsavel = "Marcos Vinícius Almoxarife" };
            var almSaude = new AlmoxarifadoLocal { Codigo = "ALM-02", Nome = "Almoxarifado da Saúde (CAF)", Responsavel = "Coordenação Saúde" };
            db.Almoxarifados.AddRange(almCentral, almSaude);

            db.Materiais.AddRange(
                new Material { Almoxarifado = almCentral, Codigo = "MAT-001", Descricao = "Papel Sulfite A4 75g (Resma 500 fls)", Unidade = "Resma", LocalizacaoFisica = "Dep 01 / Est A / Prat 02", EstoqueMinimo = 50, EstoqueMaximo = 500, QuantidadeAtual = 180, CustoMedioPonderado = 26.50m },
                new Material { Almoxarifado = almCentral, Codigo = "MAT-002", Descricao = "Cartucho Toner Laser Preto HP/Brother", Unidade = "Unid", LocalizacaoFisica = "Dep 01 / Est B / Prat 01", EstoqueMinimo = 15, EstoqueMaximo = 80, QuantidadeAtual = 24, CustoMedioPonderado = 185.00m },
                new Material { Almoxarifado = almCentral, Codigo = "MAT-003", Descricao = "Café Torrado e Moído 250g", Unidade = "Pct", LocalizacaoFisica = "Dep 01 / Est C / Prat 03", EstoqueMinimo = 40, EstoqueMaximo = 200, QuantidadeAtual = 32, CustoMedioPonderado = 14.90m },
                new Material { Almoxarifado = almSaude, Codigo = "MAT-004", Descricao = "Álcool Etílico 70% 1 Litro", Unidade = "Litro", LocalizacaoFisica = "CAF / Est A / Prat 01", EstoqueMinimo = 60, EstoqueMaximo = 400, QuantidadeAtual = 210, CustoMedioPonderado = 9.80m },
                new Material { Almoxarifado = almSaude, Codigo = "MAT-005", Descricao = "Seringa Descartável 5ml (Caixa c/ 100)", Unidade = "Caixa", LocalizacaoFisica = "CAF / Est B / Prat 04", EstoqueMinimo = 30, EstoqueMaximo = 250, QuantidadeAtual = 95, CustoMedioPonderado = 42.00m }
            );
        }

        if (!await db.BensPatrimoniais.AnyAsync(ct))
        {
            db.BensPatrimoniais.AddRange(
                new BemPatrimonial
                {
                    NumeroTombamento = "PAT-2026-0001",
                    Descricao = "Servidor Rack Dell PowerEdge R750 (Datacenter SEAF)",
                    Tipo = TipoBemPatrimonial.Movel,
                    GrupoClasse = "Equipamentos de TIC",
                    SetorLocalizacao = "Sala de TI — Secretaria de Administração e Finanças",
                    ResponsavelNome = "Administrador Vortex",
                    DataAquisicao = new DateOnly(2026, 2, 10),
                    ValorAquisicao = 42_000.00m,
                    ValorResidual = 4_200.00m,
                    VidaUtilMeses = 60,
                    SofreDepreciacao = true,
                    NumeroNotaFiscal = "NF-10421"
                },
                new BemPatrimonial
                {
                    NumeroTombamento = "PAT-2026-0002",
                    Descricao = "Notebook Corporativo Intel Core i7 16GB SSD 512GB",
                    Tipo = TipoBemPatrimonial.Movel,
                    GrupoClasse = "Equipamentos de TIC",
                    SetorLocalizacao = "Setor de Contabilidade",
                    ResponsavelNome = "Ana Paula Contadora",
                    DataAquisicao = new DateOnly(2026, 3, 5),
                    ValorAquisicao = 6_500.00m,
                    ValorResidual = 650.00m,
                    VidaUtilMeses = 60,
                    SofreDepreciacao = true,
                    NumeroNotaFiscal = "NF-10890"
                },
                new BemPatrimonial
                {
                    NumeroTombamento = "PAT-2026-0003",
                    Descricao = "Ambulância Tipo B — Unidade de Suporte Básico 0km",
                    Tipo = TipoBemPatrimonial.Movel,
                    GrupoClasse = "Veículos e Frota",
                    SetorLocalizacao = "Secretaria Municipal de Saúde",
                    ResponsavelNome = "Coordenação SAMU/SMS",
                    DataAquisicao = new DateOnly(2026, 1, 20),
                    ValorAquisicao = 295_000.00m,
                    ValorResidual = 29_500.00m,
                    VidaUtilMeses = 120,
                    SofreDepreciacao = true,
                    NumeroNotaFiscal = "NF-88412"
                },
                new BemPatrimonial
                {
                    NumeroTombamento = "PAT-2026-0004",
                    Descricao = "Paço Municipal — Edifício Sede da Prefeitura de Pacajus",
                    Tipo = TipoBemPatrimonial.Imovel,
                    GrupoClasse = "Bens Imóveis — Edificações",
                    SetorLocalizacao = "Rua Guarany, nº 600 — Centro/Altos",
                    ResponsavelNome = "Secretaria de Administração e Finanças",
                    DataAquisicao = new DateOnly(2005, 1, 1),
                    ValorAquisicao = 3_800_000.00m,
                    ValorResidual = 3_800_000.00m,
                    VidaUtilMeses = 0,
                    SofreDepreciacao = false,
                    CoordenadasImovel = "-4.1726, -38.4606"
                }
            );
        }

        await db.SaveChangesAsync(ct);
    }
}
