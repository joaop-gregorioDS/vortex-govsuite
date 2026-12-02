# Roteiro da Prova de Demonstração Técnica — PE 057/2026 (Pacajus/CE)

Roteiro prático de 15 a 20 minutos para apresentar o **Vortex GovSuite** perante comissão técnica ou em demonstração de portfólio, cobrindo o fluxo integrado dos 5 módulos exigidos no Termo de Referência (TR 4.11).

## Preparação (1 min)
- Subir ambiente limpo: `docker compose up -d`
- URLs:
  - Sistema interno: `http://localhost:8080`
  - Portal da Transparência (público, sem login): `http://localhost:8080/transparencia`
  - Documentação interativa da API: `http://localhost:5000/scalar/v1`

## Roteiro passo a passo

### 1. Segurança SIAFIC e Segregação de Funções (2 min) — TR 4.3.4.5 a 4.3.4.9
1. Na tela de login (`/login`), mostrar tentativa com CPF inválido sendo rejeitada (SIAFIC art. 11 §1º).
2. Autenticar com perfil **Pregoeiro** (`390.533.447-05` / `Vortex@2026`) e destacar o modo claro/escuro e o perfil exibido no rodapé lateral.

### 2. Licitações e Contratos → Empenho Automático (4 min) — TR 4.7.x e 4.4.63
1. Abrir **Licitações & Contratos** (`/licitacoes`): mostrar o processo **PE 057/2026** com os 5 itens do lote único.
2. Clicar em **Julgar Propostas (ME/EPP)**: mostrar o alerta automático de **empate ficto LC 123/2006**.
3. Clicar em **Exercer Lance de Desempate (-R$ 100)** → **Homologar** → **Exportar PNCP (JSON)**.
4. Clicar em **Gerar Contrato** → abrir aba **Contratos** → clicar em **Gerar Empenho Automático (1/12)** (integração direta sem redigitação!).

### 3. Contabilidade SIAFIC, Tesouraria OFX e Imutabilidade (4 min) — TR 4.3.2.x e 4.4.x
1. Abrir **Contabilidade & Orçamento** (`/contabilidade`) com o perfil **Contador** (`111.444.777-35`):
   - Na aba **Empenhos**, mostrar o empenho gerado automaticamente pelo contrato → clicar em **Liquidar** → **Pagar** (com retenção automática de ISS 5%).
   - Na aba **Tesouraria & OFX**, clicar em **Carregar OFX de Exemplo** → **Importar e Conciliar OFX**.
   - Na aba **Livro Diário (SIAFIC)**, mostrar partidas dobradas, número de controle, CPF do autor, rodapé do desenvolvedor e acionar **Estornar** (preservando o original imutável).
   - Na aba **Balancete PCASP**, mostrar `Partidas Dobradas Balanceadas (D = C)` e exportar CSV.

### 4. Almoxarifado e Patrimônio integrados à Contabilidade (3 min) — TR 4.8.x e 4.9.x
1. Em **Almoxarifado** (`/almoxarifado`), abrir inventário para demonstrar o bloqueio de movimentação (TR 4.9.16), fechar, registrar uma entrada (recalculando custo médio) e uma requisição por centro de custo, e exibir a **Curva ABC**.
2. Em **Patrimônio** (`/patrimonio`), clicar em **Executar Depreciação Mensal** (gera lançamento contábil automático) e emitir o **Termo de Responsabilidade**.

### 5. Portal da Transparência Público e Prestação de Contas (3 min) — TR 4.10.x e 4.4.60–61
1. Abrir `/transparencia` em aba anônima (sem login): mostrar a despesa recém-empenhada/paga já visível em tempo real, o **CPF mascarado pela LGPD (`***.982.247-**`)**, a barra **eMAG / Alto Contraste** e o download de **Dados Abertos CSV/JSON**.
2. Voltar ao sistema e abrir **Prestação de Contas** (`/prestacao-contas`): mostrar **RREO (Saúde 15% / Educação 25%)**, **RGF (LRF)**, **Críticas Pré-Remessa TCE/CE (tudo OK)**, download da **MSC (.xbrl)** e **Remessa SIM/TCE-CE**.
3. Encerrar em **Auditoria SIAFIC** (`/auditoria`) mostrando todos os atos rastreados por CPF, data e hora.
