import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { PagedResult } from './gov-api.service';

export interface DotacaoDto {
  id: string;
  exercicio: number;
  codigoReduzido: string;
  unidade: string;
  funcional: string;
  acao: string;
  natureza: string;
  fonte: string;
  valorInicial: number;
  valorSuplementado: number;
  valorAnulado: number;
  valorAtualizado: number;
  valorEmpenhado: number;
  saldoDisponivel: number;
}

export interface EmpenhoDto {
  id: string;
  exercicio: number;
  numero: number;
  numeroFormatado: string;
  dataEmpenho: string;
  tipo: string;
  status: string;
  credor: string;
  credorDocumento: string;
  dotacao: string;
  valorOriginal: number;
  valorAnulado: number;
  valorLiquido: number;
  valorLiquidado: number;
  valorPago: number;
  saldoALiquidar: number;
  saldoAPagar: number;
  historico: string;
  numeroProcessoLicitatorio?: string;
}

export interface ContaBancariaDto {
  id: string;
  codigoBanco: string;
  nomeBanco: string;
  agencia: string;
  numeroConta: string;
  descricao: string;
  fonte: string;
  saldoInicial: number;
  saldoAtual: number;
}

export interface LancamentoDto {
  id: string;
  numeroControle: number;
  dataLancamento: string;
  eventoCodigo: string;
  historico: string;
  documentoSuporte?: string;
  ehEstorno: boolean;
  lancamentoEstornadoId?: string;
  sistemaIdentificacao: string;
  createdByCpf?: string;
  partidas: {
    id: string;
    contaCodigo: string;
    contaTitulo: string;
    natureza: 'D' | 'C';
    valor: number;
  }[];
}

export interface BalanceteDto {
  exercicio: number;
  geradoEm: string;
  rodapeSiafic: string;
  totalDebitos: number;
  totalCreditos: number;
  balanceado: boolean;
  contas: {
    contaId: string;
    codigo: string;
    titulo: string;
    subsistema?: string;
    natureza: string;
    totalDebitos: number;
    totalCreditos: number;
    saldoFinal: number;
  }[];
}

@Injectable({ providedIn: 'root' })
export class ContabilidadeApiService {
  private readonly http = inject(HttpClient);

  getDotacoes() {
    return this.http.get<DotacaoDto[]>('/api/orcamento/dotacoes');
  }

  abrirCreditoAdicional(payload: {
    dotacaoId: string;
    tipo: number;
    atoAutorizativo: string;
    dataAto: string;
    valor: number;
    justificativa: string;
  }) {
    return this.http.post('/api/orcamento/creditos-adicionais', payload);
  }

  getEmpenhos() {
    return this.http.get<EmpenhoDto[]>('/api/contabilidade/empenhos');
  }

  emitirEmpenho(payload: {
    dotacaoId: string;
    credorId: string;
    tipo: number;
    dataEmpenho: string;
    valor: number;
    historico: string;
    numeroProcessoLicitatorio?: string;
    modalidadeLicitacao?: string;
  }) {
    return this.http.post('/api/contabilidade/empenhos', payload);
  }

  liquidarEmpenho(id: string, payload: { valor: number; dataLiquidacao: string; numeroDocumentoFiscal?: string; historico: string }) {
    return this.http.post(`/api/contabilidade/empenhos/${id}/liquidar`, payload);
  }

  pagarEmpenho(
    id: string,
    payload: {
      contaBancariaId: string;
      dataPagamento: string;
      valorBruto: number;
      valorRetencoes: number;
      descricaoRetencoes?: string;
      historico: string;
    },
  ) {
    return this.http.post(`/api/contabilidade/empenhos/${id}/pagar`, payload);
  }

  anularEmpenho(id: string, payload: { valor: number; dataAnulacao: string; motivo: string }) {
    return this.http.post(`/api/contabilidade/empenhos/${id}/anular`, payload);
  }

  getContasBancarias() {
    return this.http.get<ContaBancariaDto[]>('/api/contabilidade/contas-bancarias');
  }

  importarOfx(contaId: string, conteudoOfx: string) {
    return this.http.post<{ importados: number; ignorados: number; saldoAtual: number }>(
      `/api/contabilidade/contas-bancarias/${contaId}/importar-ofx`,
      { conteudoOfx },
    );
  }

  getLancamentos(page = 1, pageSize = 30) {
    return this.http.get<PagedResult<LancamentoDto>>(
      `/api/contabilidade/lancamentos?page=${page}&pageSize=${pageSize}`,
    );
  }

  estornarLancamento(id: string, dataEstorno: string, motivo: string) {
    return this.http.post(`/api/contabilidade/lancamentos/${id}/estornar`, { dataEstorno, motivo });
  }

  getBalancete() {
    return this.http.get<BalanceteDto>('/api/contabilidade/relatorios/balancete');
  }
}
