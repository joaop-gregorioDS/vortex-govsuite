import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';

export interface ComissaoDto {
  id: string;
  nome: string;
  portariaNumero: string;
  presidenteOuPregoeiro: string;
  equipeApoio?: string;
  vigenciaInicio: string;
  vigenciaFim: string;
}

export interface ProcessoLicitatorioDto {
  id: string;
  exercicio: number;
  numeroProcesso: string;
  modalidade: string;
  status: string;
  objeto: string;
  dataAbertura: string;
  comissao?: string;
  exclusivoMeEpp: boolean;
  valorEstimadoTotal: number;
  valorHomologadoTotal: number;
  valorContratadoTotal: number;
  saldoAContratar: number;
  dataHomologacao?: string;
  vencedor?: string;
  itens: {
    id: string;
    numeroItem: number;
    descricao: string;
    unidade: string;
    quantidade: number;
    precoMedioEstimado: number;
    valorTotal: number;
  }[];
  propostas: {
    id: string;
    credorId: string;
    credor: string;
    porte: string;
    valorGlobalOfertado: number;
    vencedora: boolean;
    emEmpateFictoMeEpp: boolean;
  }[];
}

export interface ContratoDto {
  id: string;
  exercicio: number;
  numeroContrato: string;
  processo: string;
  credor: string;
  credorDocumento: string;
  objeto: string;
  dataAssinatura: string;
  vigenciaInicio: string;
  vigenciaFim: string;
  fiscalNome?: string;
  fiscalPortaria?: string;
  status: string;
  valorOriginal: number;
  valorAditivos: number;
  valorAtualizado: number;
  valorEmpenhado: number;
  saldoAEmpenhar: number;
  valorOrdenado: number;
  saldoAOrdenar: number;
  qtdAditivos: number;
  qtdOrdens: number;
}

@Injectable({ providedIn: 'root' })
export class LicitacoesApiService {
  private readonly http = inject(HttpClient);

  getComissoes() {
    return this.http.get<ComissaoDto[]>('/api/licitacoes/comissoes');
  }

  getProcessos() {
    return this.http.get<ProcessoLicitatorioDto[]>('/api/licitacoes/processos');
  }

  julgarProcesso(id: string) {
    return this.http.post<{ resumo: string; empatesFictos: { credorId: string; credor: string; valorGlobalOfertado: number }[] }>(
      `/api/licitacoes/processos/${id}/julgar`,
      {},
    );
  }

  lanceDesempate(id: string, credorId: string, novoValorGlobal: number) {
    return this.http.post<{ message: string }>(`/api/licitacoes/processos/${id}/lance-desempate`, {
      credorId,
      novoValorGlobal,
    });
  }

  homologarProcesso(id: string) {
    return this.http.post<{ message: string }>(`/api/licitacoes/processos/${id}/homologar`, {});
  }

  exportarPncp(id: string) {
    return this.http.get<Record<string, unknown>>(`/api/licitacoes/processos/${id}/pncp`);
  }

  getContratos() {
    return this.http.get<ContratoDto[]>('/api/licitacoes/contratos');
  }

  gerarContrato(payload: {
    processoId: string;
    numeroContrato: string;
    dataAssinatura: string;
    vigenciaInicio: string;
    vigenciaFim: string;
    valorOriginal: number;
    fiscalNome: string;
    fiscalPortaria: string;
  }) {
    return this.http.post('/api/licitacoes/contratos', payload);
  }

  emitirOrdemFornecimento(
    contratoId: string,
    payload: { dataEmissao: string; valor: number; descricaoItens: string; localEntrega: string },
  ) {
    return this.http.post(`/api/licitacoes/contratos/${contratoId}/ordens-fornecimento`, payload);
  }

  solicitarEmpenho(contratoId: string, payload: { dataEmpenho: string; valor: number; historico: string }) {
    return this.http.post<{ numeroEmpenho: string; numeroControleContabil: number }>(
      `/api/licitacoes/contratos/${contratoId}/solicitar-empenho`,
      payload,
    );
  }
}
