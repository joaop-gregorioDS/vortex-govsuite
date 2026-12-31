# Vortex GovSuite — ERP de Gestão Pública Municipal

Protótipo funcional de sistema integrado de gestão pública desenvolvido pela **Vortex Tecnologia**, construído como prova de conceito a partir do Termo de Referência do **Pregão Eletrônico nº 057/2026-PE (Prefeitura Municipal de Pacajus/CE)**.

> **A demonstração usa um município fictício ("Município Exemplo/CE").** Nomes, CNPJs, valores e documentos são inventados; a aplicação não representa nenhuma prefeitura. Os arquivos em `docs/` registram o edital que orientou a prova de conceito.

O login tem duas etapas: CPF e senha, depois um código de 6 dígitos. O segundo fator é **simulado** (o código aparece na própria tela).

## Publicação na VPS

```bash
cp deploy/.env.vps.example deploy/.env   # preencha POSTGRES_PASSWORD e JWT_KEY
docker compose -f deploy/docker-compose.vps.yml --env-file deploy/.env up -d --build
sudo sh deploy/publicar-govsuite.sh      # Nginx e certificado
```

Sobe em somente leitura (`READ_ONLY=true`).

## Arquitetura e Fluxo Integrado

```mermaid
flowchart LR
    LIC["Licitações<br/>Lei 14.133 + ME/EPP + PNCP"] --> CTR["Contratos<br/>Controle de Saldos"]
    CTR -->|"Empenho Automático"| EMP["Contabilidade SIAFIC<br/>Partidas Dobradas Imutáveis"]
    ALM["Almoxarifado<br/>Custo Médio + Curva ABC"] -->|"Contabilização"| EMP
    PAT["Patrimônio<br/>Depreciação Mensal"] -->|"Contabilização"| EMP
    EMP -->|"Tempo Real + LGPD"| PORTAL["Portal da Transparência<br/>Acesso Livre + Dados Abertos"]
    EMP --> PC["Prestação de Contas<br/>RREO, RGF, MSC XBRL, SIM"]
```

## Módulos Entregues (Lote Único)

| Módulo | Destaques de Conformidade |
|---|---|
| **1. Contabilidade & Orçamento (SIAFIC)** | Motor de partidas dobradas em contas analíticas, **triggers PostgreSQL de imutabilidade** (correção só por estorno), bloqueios de calendário (dia 25 / 30 jan / fim fev), LOA, créditos adicionais, empenho, liquidação, pagamento com retenções, restos a pagar, conciliação `.ofx` e Balancete PCASP. |
| **2. Licitações & Contratos (Lei 14.133)** | Processos, detecção automática de **empate ficto ME/EPP** (LC 123/2006) com lance de desempate, exportação JSON **PNCP**, contratos, aditivos, ordens de fornecimento, controle rigoroso de saldos e **empenho automático na Contabilidade**. |
| **3. Almoxarifado** | Entradas com recálculo de **custo médio ponderado**, requisições por centro de custo, bloqueio de movimentações durante inventário aberto, relatório **Curva ABC** e contabilização automática. |
| **4. Patrimônio** | Tombamento, transferências com histórico, **depreciação mensal automática** respeitando valor residual, impairment, **Termo de Guarda e Responsabilidade** e contabilização automática. |
| **5. Portal da Transparência** | Rota pública `/transparencia` sem login, atualização em tempo real, **mascaramento LGPD de CPFs (`***.xxx.xxx-**`)**, acessibilidade **eMAG / Alto Contraste** e **Dados Abertos (CSV e JSON)**. |
| **Governança & Prestação de Contas** | Login obrigatório por CPF válido, 7 perfis RBAC, trilha de auditoria SIAFIC, **RREO (Saúde 15% / Educação 25%)**, **RGF (LRF)**, **Críticas Pré-Remessa TCE/CE**, exportação **MSC (.xbrl)**, **SIM/TCE-CE** e validação de Folha CSV. |

## Stack Técnica
- **Frontend:** Angular 22 (standalone, Signals, lazy loading) + Angular Material M3 (tema Vortex claro/escuro)
- **Backend:** ASP.NET Core (.NET 10) em monólito modular + EF Core + ASP.NET Identity (JWT por CPF)
- **Banco de Dados:** PostgreSQL 17 (com triggers de imutabilidade SIAFIC)
- **Infra & CI:** Docker Compose (dev e produção homelab com Caddy + Cloudflare Tunnel + Uptime Kuma) + GitHub Actions

## Como Rodar Localmente

```bash
docker compose up -d --build
```

- **Sistema Interno:** http://localhost:8080
- **Portal da Transparência (sem login):** http://localhost:8080/transparencia
- **Documentação da API (Scalar):** http://localhost:5000/scalar/v1

### Teste E2E do Fluxo Completo (todos os 5 módulos)
```bash
chmod +x scripts/e2e-fluxo-completo.sh
./scripts/e2e-fluxo-completo.sh
```

### Usuários de Demonstração (Senha: `Vortex@2026`)
| Perfil (Segregação SIAFIC) | CPF |
|---|---|
| Administrador | `529.982.247-25` |
| Contador | `111.444.777-35` |
| Pregoeiro / Licitações | `390.533.447-05` |
| Almoxarife | `153.509.460-56` |
| Patrimônio | `714.287.938-60` |
| Controle Interno | `045.791.340-10` |
| Ordenador de Despesas | `862.883.667-57` |

## Documentação
- [Matriz de Rastreabilidade (TR PE 057/2026)](docs/rastreabilidade.md)
- [Roteiro da Prova de Demonstração Técnica](docs/roteiro-demonstracao.md)
- [Runbook do Servidor Homelab](deploy/homelab.md)
- [Documentos do Edital](docs/edital/)
