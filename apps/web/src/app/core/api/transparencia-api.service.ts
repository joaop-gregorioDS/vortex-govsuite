import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';

export interface TransparenciaResumoDto {
  entidade: string;
  cnpj: string;
  municipio: string;
  uf: string;
  exercicio: number;
  atualizadoEm: string;
  rodapeSiafic: string;
  orcamentoAutorizado: number;
  totalEmpenhado: number;
  totalLiquidado: number;
  totalPago: number;
  receitaPrevista: number;
  receitaArrecadada: number;
  qtdLicitacoes: number;
  qtdContratos: number;
}

export interface TransparenciaDespesaDto {
  id: string;
  numeroEmpenho: string;
  dataEmpenho: string;
  tipo: string;
  status: string;
  credor: string;
  documentoCredor: string;
  unidadeOrcamentaria: string;
  funcaoSubfuncao: string;
  naturezaDespesa: string;
  fonteRecurso: string;
  processoLicitatorio: string;
  modalidade: string;
  valorEmpenhado: number;
  valorLiquidado: number;
  valorPago: number;
  historico: string;
}

export interface TransparenciaReceitaDto {
  id: string;
  codigoNatureza: string;
  descricaoNatureza: string;
  fonteRecurso: string;
  valorPrevisto: number;
  valorArrecadado: number;
  percentualRealizado: number;
}

export interface TransparenciaLicitacaoDto {
  id: string;
  numeroProcesso: string;
  modalidade: string;
  status: string;
  dataAbertura: string;
  objeto: string;
  valorEstimadoTotal: number;
  valorHomologadoTotal: number;
  vencedor: string;
}

export interface TransparenciaContratoDto {
  id: string;
  numeroContrato: string;
  processo: string;
  credor: string;
  documentoCredor: string;
  objeto: string;
  vigenciaInicio: string;
  vigenciaFim: string;
  fiscalNome?: string;
  status: string;
  valorAtualizado: number;
  valorEmpenhado: number;
}

@Injectable({ providedIn: 'root' })
export class TransparenciaApiService {
  private readonly http = inject(HttpClient);

  getResumo() {
    return this.http.get<TransparenciaResumoDto>('/api/transparencia/resumo');
  }

  getDespesas(busca = '') {
    const params = busca.trim() ? new HttpParams().set('busca', busca.trim()) : undefined;
    return this.http.get<TransparenciaDespesaDto[]>('/api/transparencia/despesas', { params });
  }

  getReceitas() {
    return this.http.get<TransparenciaReceitaDto[]>('/api/transparencia/receitas');
  }

  getLicitacoes() {
    return this.http.get<TransparenciaLicitacaoDto[]>('/api/transparencia/licitacoes');
  }

  getContratos() {
    return this.http.get<TransparenciaContratoDto[]>('/api/transparencia/contratos');
  }
}
