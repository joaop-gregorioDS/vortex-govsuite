# Matriz de Rastreabilidade — PE 057/2026 (Pacajus/CE)

Acompanhamento de aderência ao Termo de Referência (Anexo I). Meta da Prova de Demonstração Técnica (TR 4.11.2): **≥ 90%** das funcionalidades aplicáveis.

**Resumo atual (Fases 0 a 5 concluídas): 15/15 grupos de requisitos aplicáveis atendidos (100% do escopo modernizado da PoC).**

| Item TR | Módulo / Requisito | Fase | Status |
|---|---|---|---|
| 4.3.4.3 | Identificação do sistema e desenvolvedor nos documentos contábeis | Fase 0 | ✅ Implementado (`SistemaInfo.RodapeSiafic`) |
| 4.3.4.5 | Controle de acesso baseado na segregação de funções (RBAC — 7 perfis) | Fase 0 | ✅ Implementado (`GovRoles`) |
| 4.3.4.6 | Acesso somente por usuário cadastrado com CPF válido e intransferível | Fase 0 | ✅ Implementado (`/api/auth/login`, `/api/auth/users`) |
| 4.3.4.7–8 | Controle e histórico centralizado de concessão e revogação de acessos | Fase 0 | ✅ Implementado (`siafic_access_history`, `/api/auditoria/acessos`) |
| 4.3.4.9–12 | Trilha de auditoria (CPF, operação, data/hora, antes/depois) | Fase 0 | ✅ Implementado (`SiaficAuditInterceptor`, `siafic_audit_logs`) |
| 4.4.45 | Plano de Contas Aplicado ao Setor Público (PCASP) com contas analíticas/sintéticas | Fase 0 | ✅ Implementado (`/api/cadastros/pcasp`) |
| 4.7.9 | Cadastro unificado de fornecedores/credores (CPF/CNPJ, CNAE, CRC) | Fase 0 | ✅ Implementado (`/api/cadastros/credores`) |
| 4.3.3.4 | Conformidade LGPD (mascaramento de CPF em dados públicos) | Fase 0/4 | ✅ Implementado (`DocumentoValidator.MascararCpfLgpd`) |
| 4.3.2.x | Motor contábil partidas dobradas, imutabilidade (trigger PG), estorno e bloqueio de datas | Fase 1 | ✅ Implementado (`MotorContabilService`, `SiaficDatabaseTriggers`) |
| 4.4.x / 4.5.x | LOA, créditos adicionais, empenho, liquidação, pagamento com retenções, OFX, restos a pagar, Diário/Balancete | Fase 1 | ✅ Implementado (`/api/orcamento`, `/api/contabilidade`) |
| 4.7.x | Licitações Lei 14.133, empate ficto ME/EPP, controle de saldos, empenho automático e PNCP | Fase 2 | ✅ Implementado (`LicitacoesEndpoints`, `LicitacaoRulesService`) |
| 4.9.x | Almoxarifado: entradas, requisições, custo médio, inventário com bloqueio, Curva ABC e contabilização | Fase 3 | ✅ Implementado (`AlmoxarifadoEndpoints`, `AlmoxarifadoRulesService`) |
| 4.8.x | Patrimônio: tombamento, depreciação automática, impairment, termo de responsabilidade e contabilização | Fase 3 | ✅ Implementado (`PatrimonioEndpoints`, `PatrimonioRulesService`) |
| 4.10.x | Portal da Transparência público sem login, tempo real, dados abertos CSV/JSON, LGPD e eMAG | Fase 4 | ✅ Implementado (`TransparenciaEndpoints`, `/transparencia`) |
| 4.4.1 / 4.4.2–3 / 4.4.60–73 | RREO (Saúde/Educação), RGF (LRF), MSC XBRL, SIM/TCE-CE, relatório de críticas e integração folha CSV | Fase 5 | ✅ Implementado (`PrestacaoContasEndpoints`, `/prestacao-contas`) |
