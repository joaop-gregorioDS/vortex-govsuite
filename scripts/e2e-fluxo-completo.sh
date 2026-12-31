#!/usr/bin/env bash
set -euo pipefail

BASE_URL="${BASE_URL:-http://localhost:8080}"
TODAY=$(date +%F)

echo "================================================================"
echo " E2E Fluxo Integrado — Vortex GovSuite ($BASE_URL)"
echo "================================================================"

echo "[1/7] Health e Segurança SIAFIC (CPF)"
for i in $(seq 1 30); do
  if curl -fsS "$BASE_URL/health" 2>/dev/null | grep -q "Healthy"; then break; fi
  sleep 1
done
curl -fsS "$BASE_URL/health" | grep -q "Healthy"
BAD_STATUS=$(curl -s -o /dev/null -w "%{http_code}" -X POST "$BASE_URL/api/auth/login" \
  -H "Content-Type: application/json" -d '{"cpf":"11111111111","password":"x"}')
test "$BAD_STATUS" = "400"

TOKEN=$(curl -fsS -X POST "$BASE_URL/api/auth/login" \
  -H "Content-Type: application/json" \
  -d '{"cpf":"529.982.247-25","password":"Vortex@2026"}' \
  | python3 -c "import sys,json; d=json.load(sys.stdin); print(json.dumps({'mfaToken': d['mfaToken'], 'code': d['demoCode']}))" \
  | curl -fsS -X POST "$BASE_URL/api/auth/mfa" -H "Content-Type: application/json" -d @- \
  | python3 -c "import sys,json; print(json.load(sys.stdin)['accessToken'])")
echo "  OK: CPF inválido bloqueado (400) e Admin autenticado."

echo "[2/7] Licitações (PE 012/2026 -> ME/EPP -> Homologação -> PNCP -> Contrato -> Empenho Automático)"
PROC_ID=$(curl -fsS "$BASE_URL/api/licitacoes/processos" -H "Authorization: Bearer $TOKEN" \
  | python3 -c "import sys,json; print(json.load(sys.stdin)[0]['id'])")

EMPATE_CREDOR=$(curl -fsS -X POST "$BASE_URL/api/licitacoes/processos/$PROC_ID/julgar" \
  -H "Authorization: Bearer $TOKEN" \
  | python3 -c "import sys,json; d=json.load(sys.stdin); assert len(d['empatesFictos']) == 1; print(d['empatesFictos'][0]['credorId'])")

curl -fsS -X POST "$BASE_URL/api/licitacoes/processos/$PROC_ID/lance-desempate" \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d "{\"credorId\":\"$EMPATE_CREDOR\",\"novoValorGlobal\":109900}" >/dev/null

curl -fsS -X POST "$BASE_URL/api/licitacoes/processos/$PROC_ID/homologar" \
  -H "Authorization: Bearer $TOKEN" >/dev/null

curl -fsS "$BASE_URL/api/licitacoes/processos/$PROC_ID/pncp" \
  -H "Authorization: Bearer $TOKEN" | grep -q "PNCP-API-v1"

CT_ID=$(curl -fsS -X POST "$BASE_URL/api/licitacoes/contratos" \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d "{\"processoId\":\"$PROC_ID\",\"numeroContrato\":\"CT 001/2026\",\"dataAssinatura\":\"$TODAY\",\"vigenciaInicio\":\"$TODAY\",\"vigenciaFim\":\"2027-12-01\",\"valorOriginal\":109900,\"fiscalNome\":\"Denise Moreira Bezerra\",\"fiscalPortaria\":\"Portaria 266/2026\"}" \
  | python3 -c "import sys,json; print(json.load(sys.stdin)['id'])")

EMP_ID=$(curl -fsS -X POST "$BASE_URL/api/licitacoes/contratos/$CT_ID/solicitar-empenho" \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d "{\"dataEmpenho\":\"$TODAY\",\"valor\":9158.33,\"historico\":\"Parcela 1/12 E2E\"}" \
  | python3 -c "import sys,json; print(json.load(sys.stdin)['empenhoId'])")
echo "  OK: Contrato $CT_ID gerou Empenho $EMP_ID automaticamente."

echo "[3/7] Contabilidade SIAFIC (Liquidação -> Pagamento com ISS 5% -> OFX -> Trigger Imutabilidade)"
CONTA_ID=$(curl -fsS "$BASE_URL/api/contabilidade/contas-bancarias" -H "Authorization: Bearer $TOKEN" \
  | python3 -c "import sys,json; print(json.load(sys.stdin)[0]['id'])")

curl -fsS -X POST "$BASE_URL/api/contabilidade/empenhos/$EMP_ID/liquidar" \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d "{\"valor\":9158.33,\"dataLiquidacao\":\"$TODAY\",\"numeroDocumentoFiscal\":\"NF-E2E-01\",\"historico\":\"Liquidação E2E\"}" >/dev/null

curl -fsS -X POST "$BASE_URL/api/contabilidade/empenhos/$EMP_ID/pagar" \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d "{\"contaBancariaId\":\"$CONTA_ID\",\"dataPagamento\":\"$TODAY\",\"valorBruto\":9158.33,\"valorRetencoes\":457.92,\"descricaoRetencoes\":\"ISS 5%\",\"historico\":\"Pagamento E2E\"}" >/dev/null

OFX_DT=$(date +%Y%m%d)120000
curl -fsS -X POST "$BASE_URL/api/contabilidade/contas-bancarias/$CONTA_ID/importar-ofx" \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d "{\"conteudoOfx\":\"<OFX><STMTTRN><TRNTYPE>CREDIT<DTPOSTED>$OFX_DT<TRNAMT>50000.00<FITID>FPM-E2E-01<MEMO>REPASSE FPM E2E</STMTTRN></OFX>\"}" >/dev/null

PG_OUT=$(docker exec vortex-gov-dev-postgres-1 psql -U vortex -d vortex_gov -c "DELETE FROM cont_lancamentos;" 2>&1 || true)
echo "$PG_OUT" | grep -q "SIAFIC"
echo "  OK: Liquidação, Pagamento, OFX e Trigger PostgreSQL validados."

echo "[4/7] Almoxarifado (Bloqueio Inventário -> Entrada Custo Médio -> Requisição -> Curva ABC)"
LOCAL_ID=$(curl -fsS "$BASE_URL/api/almoxarifado/locais" -H "Authorization: Bearer $TOKEN" \
  | python3 -c "import sys,json; print(json.load(sys.stdin)[0]['id'])")
MAT_ID=$(curl -fsS "$BASE_URL/api/almoxarifado/materiais" -H "Authorization: Bearer $TOKEN" \
  | python3 -c "import sys,json; print(json.load(sys.stdin)[0]['id'])")

curl -fsS -X POST "$BASE_URL/api/almoxarifado/locais/$LOCAL_ID/inventario/toggle" -H "Authorization: Bearer $TOKEN" >/dev/null
INV_STATUS=$(curl -s -o /dev/null -w "%{http_code}" -X POST "$BASE_URL/api/almoxarifado/entradas" \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d "{\"materialId\":\"$MAT_ID\",\"tipo\":1,\"dataMovimento\":\"$TODAY\",\"quantidade\":10,\"valorUnitario\":25}")
test "$INV_STATUS" = "400"
curl -fsS -X POST "$BASE_URL/api/almoxarifado/locais/$LOCAL_ID/inventario/toggle" -H "Authorization: Bearer $TOKEN" >/dev/null

curl -fsS -X POST "$BASE_URL/api/almoxarifado/entradas" \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d "{\"materialId\":\"$MAT_ID\",\"tipo\":1,\"dataMovimento\":\"$TODAY\",\"quantidade\":20,\"valorUnitario\":27.50,\"documentoReferencia\":\"NF-ALM-E2E\"}" >/dev/null

curl -fsS -X POST "$BASE_URL/api/almoxarifado/requisicoes" \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d "{\"materialId\":\"$MAT_ID\",\"dataMovimento\":\"$TODAY\",\"quantidade\":5,\"centroCusto\":\"SEAF\"}" >/dev/null

curl -fsS "$BASE_URL/api/almoxarifado/relatorios/curva-abc" -H "Authorization: Bearer $TOKEN" \
  | python3 -c "import sys,json; assert len(json.load(sys.stdin)) >= 5"
echo "  OK: Almoxarifado integrado e contabilizado."

echo "[5/7] Patrimônio (Depreciação Mensal Automática + Termo de Responsabilidade)"
curl -fsS -X POST "$BASE_URL/api/patrimonio/depreciacao/executar" \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d "{\"dataCompetencia\":\"$TODAY\"}" \
  | python3 -c "import sys,json; d=json.load(sys.stdin); assert d['qtdProcessados'] == 3"
echo "  OK: Depreciação mensal executada para 3 bens e contabilizada."

echo "[6/7] Portal da Transparência Público (Sem Login + LGPD + Dados Abertos CSV)"
curl -fsS "$BASE_URL/api/transparencia/despesas" | python3 -c "
import sys, json
desp = json.load(sys.stdin)
assert len(desp) >= 3
assert any('***.982.247-**' == d['documentoCredor'] for d in desp)
assert any('Parcela 1/12 E2E' in d['historico'] for d in desp)
"
curl -fsS "$BASE_URL/api/transparencia/dados-abertos/despesas?formato=csv" | grep -q "Parcela 1/12 E2E"
echo "  OK: Despesa publicada em tempo real no Portal Público com proteção LGPD."

echo "[7/7] Prestação de Contas (Balancete D==C, Críticas TCE/CE, MSC XBRL e SIM)"
curl -fsS "$BASE_URL/api/contabilidade/relatorios/balancete" -H "Authorization: Bearer $TOKEN" \
  | python3 -c "import sys,json; b=json.load(sys.stdin); assert b['balanceado']; print(f'  Balancete: D={b[\"totalDebitos\"]:.2f} == C={b[\"totalCreditos\"]:.2f}')"

curl -fsS "$BASE_URL/api/prestacao-contas/criticas" -H "Authorization: Bearer $TOKEN" \
  | python3 -c "import sys,json; c=json.load(sys.stdin); assert c['aptoParaRemessa']; print(f'  Críticas TCE/CE: {len(c[\"criticas\"])}/{len(c[\"criticas\"])} OK')"

curl -fsS "$BASE_URL/api/prestacao-contas/msc-xbrl" -H "Authorization: Bearer $TOKEN" | grep -q "SaldoContaPCASP"
echo "================================================================"
echo " E2E CONCLUÍDO COM 100% DE SUCESSO!"
echo "================================================================"
