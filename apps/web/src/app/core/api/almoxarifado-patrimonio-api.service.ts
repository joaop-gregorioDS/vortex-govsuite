import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';

export interface AlmoxarifadoLocalDto {
  id: string;
  codigo: string;
  nome: string;
  responsavel?: string;
  inventarioAberto: boolean;
}

export interface MaterialDto {
  id: string;
  almoxarifadoId: string;
  almoxarifado: string;
  inventarioAberto: boolean;
  codigo: string;
  descricao: string;
  unidade: string;
  localizacaoFisica?: string;
  estoqueMinimo: number;
  estoqueMaximo: number;
  quantidadeAtual: number;
  custoMedioPonderado: number;
  valorTotalEstoque: number;
  abaixoDoMinimo: boolean;
}

export interface CurvaAbcDto {
  materialId: string;
  codigo: string;
  descricao: string;
  quantidadeAtual: number;
  custoMedio: number;
  valorTotal: number;
  percentualValor: number;
  percentualAcumulado: number;
  classeAbc: 'A' | 'B' | 'C';
}

export interface BemPatrimonialDto {
  id: string;
  numeroTombamento: string;
  descricao: string;
  tipo: string;
  grupoClasse: string;
  setorLocalizacao: string;
  responsavelNome: string;
  estadoConservacao: string;
  status: string;
  dataAquisicao: string;
  valorAquisicao: number;
  valorResidual: number;
  vidaUtilMeses: number;
  sofreDepreciacao: boolean;
  depreciacaoAcumulada: number;
  impairmentAcumulado: number;
  valorLiquidoContabil: number;
  ultimaDepreciacaoEm?: string;
}

@Injectable({ providedIn: 'root' })
export class AlmoxarifadoPatrimonioApiService {
  private readonly http = inject(HttpClient);

  getLocais() {
    return this.http.get<AlmoxarifadoLocalDto[]>('/api/almoxarifado/locais');
  }

  toggleInventario(localId: string) {
    return this.http.post<{ message: string; inventarioAberto: boolean }>(
      `/api/almoxarifado/locais/${localId}/inventario/toggle`,
      {},
    );
  }

  getMateriais() {
    return this.http.get<MaterialDto[]>('/api/almoxarifado/materiais');
  }

  registrarEntrada(payload: {
    materialId: string;
    tipo: number;
    dataMovimento: string;
    quantidade: number;
    valorUnitario: number;
    documentoReferencia?: string;
  }) {
    return this.http.post<{ message: string; numeroControleContabil: number }>('/api/almoxarifado/entradas', payload);
  }

  registrarRequisicao(payload: {
    materialId: string;
    dataMovimento: string;
    quantidade: number;
    centroCusto: string;
  }) {
    return this.http.post<{ message: string; numeroControleContabil: number }>('/api/almoxarifado/requisicoes', payload);
  }

  getCurvaAbc() {
    return this.http.get<CurvaAbcDto[]>('/api/almoxarifado/relatorios/curva-abc');
  }

  getBens() {
    return this.http.get<BemPatrimonialDto[]>('/api/patrimonio/bens');
  }

  executarDepreciacao(dataCompetencia: string) {
    return this.http.post<{ message: string; qtdProcessados: number; totalDepreciado: number }>(
      '/api/patrimonio/depreciacao/executar',
      { dataCompetencia },
    );
  }

  transferirBem(id: string, payload: { novoSetor: string; novoResponsavel: string; dataTransferencia: string; motivo: string }) {
    return this.http.post<{ message: string }>(`/api/patrimonio/bens/${id}/transferir`, payload);
  }

  baixarBem(id: string, payload: { dataBaixa: string; motivo: string }) {
    return this.http.post<{ message: string }>(`/api/patrimonio/bens/${id}/baixar`, payload);
  }

  getTermoResponsabilidade(id: string) {
    return this.http.get<Record<string, unknown>>(`/api/patrimonio/bens/${id}/termo-responsabilidade`);
  }
}
