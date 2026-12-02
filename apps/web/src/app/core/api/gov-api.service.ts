import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';

export interface DashboardResumo {
  sistema: string;
  desenvolvedor: string;
  versao: string;
  rodapeSiafic: string;
  entidade: string;
  exercicio: number;
  contadores: {
    orgaos: number;
    unidadesOrcamentarias: number;
    credores: number;
    contasPcasp: number;
    fontesRecurso: number;
    usuariosAtivos: number;
    eventosAuditoria: number;
  };
}

export interface OrgaoDto {
  id: string;
  codigo: string;
  nome: string;
  sigla?: string;
  unidades: { id: string; codigo: string; nome: string; ordenadorNome?: string }[];
}

export interface CredorDto {
  id: string;
  tipoPessoa: number;
  documento: string;
  razaoSocial: string;
  nomeFantasia?: string;
  porte: number;
  cnaePrincipal?: string;
  municipio?: string;
  uf?: string;
  numeroCrc?: string;
  validadeCrc?: string;
}

export interface ContaPcaspDto {
  id: string;
  codigo: string;
  titulo: string;
  classe: number;
  naturezaSaldo: number;
  analitica: boolean;
  subsistema?: string;
}

export interface AuditLogDto {
  id: number;
  userCpf: string;
  userName?: string;
  entityName: string;
  entityId: string;
  operation: string;
  occurredAt: string;
  ipAddress?: string;
}

export interface AccessHistoryDto {
  id: string;
  targetUserCpf: string;
  action: string;
  details?: string;
  performedByCpf: string;
  occurredAt: string;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface PublicInfoDto {
  sistema: string;
  desenvolvedor: string;
  versao: string;
  entidade: string;
  cnpj: string;
  municipio: string;
  uf: string;
  exercicio: number;
  ambienteDemo: boolean;
}

@Injectable({ providedIn: 'root' })
export class GovApiService {
  private readonly http = inject(HttpClient);

  getPublicInfo() {
    return this.http.get<PublicInfoDto>('/api/public/info');
  }

  getDashboardResumo() {
    return this.http.get<DashboardResumo>('/api/dashboard/resumo');
  }

  getOrgaos() {
    return this.http.get<OrgaoDto[]>('/api/cadastros/orgaos');
  }

  getCredores(busca = '') {
    let params = new HttpParams();
    if (busca.trim()) params = params.set('busca', busca.trim());
    return this.http.get<PagedResult<CredorDto>>('/api/cadastros/credores', { params });
  }

  createCredor(payload: Partial<CredorDto>) {
    return this.http.post<CredorDto>('/api/cadastros/credores', payload);
  }

  getPcasp(apenasAnaliticas = false) {
    const params = apenasAnaliticas ? new HttpParams().set('apenasAnaliticas', 'true') : undefined;
    return this.http.get<ContaPcaspDto[]>('/api/cadastros/pcasp', { params });
  }

  getAuditLogs(page = 1, pageSize = 25) {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<PagedResult<AuditLogDto>>('/api/auditoria/logs', { params });
  }

  getAccessHistory(page = 1, pageSize = 25) {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<PagedResult<AccessHistoryDto>>('/api/auditoria/acessos', { params });
  }
}
