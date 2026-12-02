import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatTabsModule } from '@angular/material/tabs';
import {
  ComissaoDto,
  ContratoDto,
  LicitacoesApiService,
  ProcessoLicitatorioDto,
} from '../../core/api/licitacoes-api.service';

@Component({
  selector: 'app-licitacoes',
  standalone: true,
  imports: [CurrencyPipe, MatTabsModule, MatCardModule, MatButtonModule, MatIconModule],
  template: `
    <div class="page-header">
      <div>
        <h1>Licitações e Contratos (Lei 14.133/2021)</h1>
        <p class="subtitle">
          Processos licitatórios, tratamento ME/EPP (LC 123/2006), controle de saldos, empenho automático na Contabilidade e exportação PNCP.
        </p>
      </div>
      <button mat-stroked-button (click)="recarregar()">
        <mat-icon>refresh</mat-icon>
        Atualizar
      </button>
    </div>

    @if (feedback()) {
      <div class="feedback-banner" [class.error]="feedbackErro()">
        <span>{{ feedback() }}</span>
        <button mat-icon-button (click)="feedback.set(null)"><mat-icon>close</mat-icon></button>
      </div>
    }

    <mat-tab-group>
      <!-- ABA 1: PROCESSOS -->
      <mat-tab label="Processos Licitatórios">
        <div class="tab-body">
          @for (p of processos(); track p.id) {
            <mat-card class="proc-card">
              <div class="proc-head">
                <div>
                  <span class="badge primary">{{ p.numeroProcesso }}</span>
                  <span class="badge">{{ p.modalidade }}</span>
                  <span class="badge" [class.ok]="p.status === 'Homologado'" [class.warn]="p.status !== 'Homologado'">
                    {{ p.status }}
                  </span>
                </div>
                <div class="btn-row">
                  @if (p.status !== 'Homologado') {
                    <button mat-stroked-button (click)="julgar(p)">Julgar Propostas (ME/EPP)</button>
                    <button mat-flat-button (click)="homologar(p)">Homologar</button>
                  } @else if (p.saldoAContratar > 0) {
                    <button mat-flat-button (click)="gerarContrato(p)">Gerar Contrato</button>
                  }
                  <button mat-stroked-button (click)="baixarPncp(p)">
                    <mat-icon>cloud_upload</mat-icon>
                    Exportar PNCP (JSON)
                  </button>
                </div>
              </div>

              <p class="proc-obj">{{ p.objeto }}</p>
              <div class="proc-meta">
                <span>Estimado: <strong>{{ p.valorEstimadoTotal | currency: 'BRL' }}</strong></span>
                <span>Homologado: <strong>{{ p.valorHomologadoTotal | currency: 'BRL' }}</strong></span>
                <span>Contratado: <strong>{{ p.valorContratadoTotal | currency: 'BRL' }}</strong></span>
                <span>Saldo a Contratar: <strong>{{ p.saldoAContratar | currency: 'BRL' }}</strong></span>
                @if (p.comissao) {
                  <span>{{ p.comissao }}</span>
                }
              </div>

              @if (p.itens.length > 0) {
                <h4>Itens do Lote ({{ p.itens.length }})</h4>
                <div class="table-wrap">
                  <table class="gov-table">
                    <thead>
                      <tr>
                        <th>#</th>
                        <th>Descrição</th>
                        <th>Qtd.</th>
                        <th>Média Unit.</th>
                        <th>Total Estimado</th>
                      </tr>
                    </thead>
                    <tbody>
                      @for (it of p.itens; track it.id) {
                        <tr>
                          <td>{{ it.numeroItem }}</td>
                          <td>{{ it.descricao }}</td>
                          <td>{{ it.quantidade }} {{ it.unidade }}</td>
                          <td>{{ it.precoMedioEstimado | currency: 'BRL' }}</td>
                          <td><strong>{{ it.valorTotal | currency: 'BRL' }}</strong></td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </div>
              }

              @if (p.propostas.length > 0) {
                <h4>Propostas dos Licitantes</h4>
                <div class="table-wrap">
                  <table class="gov-table">
                    <thead>
                      <tr>
                        <th>Licitante</th>
                        <th>Porte</th>
                        <th>Valor Global</th>
                        <th>Situação</th>
                        <th>Ação</th>
                      </tr>
                    </thead>
                    <tbody>
                      @for (pr of p.propostas; track pr.id) {
                        <tr>
                          <td><strong>{{ pr.credor }}</strong></td>
                          <td><span class="badge">{{ pr.porte }}</span></td>
                          <td><strong>{{ pr.valorGlobalOfertado | currency: 'BRL' }}</strong></td>
                          <td>
                            @if (pr.vencedora) {
                              <span class="badge ok">Vencedora</span>
                            } @else if (pr.emEmpateFictoMeEpp) {
                              <span class="badge warn">Empate Ficto ME/EPP (LC 123)</span>
                            } @else {
                              <span class="muted">Classificada</span>
                            }
                          </td>
                          <td>
                            @if (pr.emEmpateFictoMeEpp && p.status !== 'Homologado') {
                              <button mat-flat-button (click)="exercerDesempate(p, pr.credorId)">
                                Exercer Lance de Desempate (-R$ 100)
                              </button>
                            }
                          </td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </div>
              }
            </mat-card>
          }
        </div>
      </mat-tab>

      <!-- ABA 2: CONTRATOS & INTEGRAÇÃO CONTÁBIL -->
      <mat-tab label="Contratos & Empenho Automático">
        <div class="tab-body">
          @for (c of contratos(); track c.id) {
            <mat-card class="proc-card">
              <div class="proc-head">
                <div>
                  <span class="badge primary">{{ c.numeroContrato }}</span>
                  <span class="badge">{{ c.processo }}</span>
                  <span class="badge ok">{{ c.status }}</span>
                </div>
                <div class="btn-row">
                  @if (c.saldoAEmpenhar > 0) {
                    <button mat-flat-button (click)="solicitarEmpenho(c)">
                      <mat-icon>send</mat-icon>
                      Gerar Empenho Automático (1/12)
                    </button>
                  }
                  @if (c.saldoAOrdenar > 0) {
                    <button mat-stroked-button (click)="emitirOrdem(c)">
                      Emitir Ordem de Fornecimento
                    </button>
                  }
                </div>
              </div>

              <p class="proc-obj"><strong>{{ c.credor }}</strong> — {{ c.objeto }}</p>
              <div class="proc-meta">
                <span>Atualizado: <strong>{{ c.valorAtualizado | currency: 'BRL' }}</strong></span>
                <span>Empenhado: <strong>{{ c.valorEmpenhado | currency: 'BRL' }}</strong></span>
                <span>Saldo a Empenhar: <strong class="ok-text">{{ c.saldoAEmpenhar | currency: 'BRL' }}</strong></span>
                <span>Ordenado: <strong>{{ c.valorOrdenado | currency: 'BRL' }}</strong></span>
                <span>Fiscal: {{ c.fiscalNome }} ({{ c.fiscalPortaria }})</span>
              </div>
            </mat-card>
          } @empty {
            <mat-card class="proc-card">
              <p class="muted">
                Nenhum contrato firmado ainda. Homologue o processo <strong>PE 057/2026</strong> na aba anterior e clique em <strong>Gerar Contrato</strong>.
              </p>
            </mat-card>
          }
        </div>
      </mat-tab>

      <!-- ABA 3: COMISSÕES -->
      <mat-tab label="Comissões e Pregoeiros">
        <div class="tab-body">
          <div class="table-wrap">
            <table class="gov-table">
              <thead>
                <tr>
                  <th>Comissão</th>
                  <th>Portaria</th>
                  <th>Pregoeiro / Presidente</th>
                  <th>Equipe de Apoio</th>
                  <th>Vigência</th>
                </tr>
              </thead>
              <tbody>
                @for (com of comissoes(); track com.id) {
                  <tr>
                    <td><strong>{{ com.nome }}</strong></td>
                    <td>{{ com.portariaNumero }}</td>
                    <td>{{ com.presidenteOuPregoeiro }}</td>
                    <td>{{ com.equipeApoio ?? '—' }}</td>
                    <td>{{ com.vigenciaInicio }} a {{ com.vigenciaFim }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>
      </mat-tab>
    </mat-tab-group>
  `,
  styles: `
    .tab-body {
      padding-top: 18px;
      display: flex;
      flex-direction: column;
      gap: 16px;
    }

    .proc-card {
      padding: 20px !important;
      border-radius: 14px !important;
      border: 1px solid var(--mat-sys-outline-variant);

      h4 {
        margin: 16px 0 8px;
        font-size: 0.9rem;
      }
    }

    .proc-head {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 10px;

      > div {
        display: flex;
        align-items: center;
        gap: 8px;
        flex-wrap: wrap;
      }
    }

    .btn-row {
      display: flex;
      gap: 8px;
      flex-wrap: wrap;
    }

    .proc-obj {
      margin: 12px 0 8px;
      font-size: 0.92rem;
      line-height: 1.5;
    }

    .proc-meta {
      display: flex;
      flex-wrap: wrap;
      gap: 16px;
      font-size: 0.84rem;
      color: var(--mat-sys-on-surface-variant);
    }

    .ok-text {
      color: #15803d;
    }

    .muted {
      color: var(--mat-sys-on-surface-variant);
      font-size: 0.84rem;
    }

    .feedback-banner {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 8px 14px;
      border-radius: 10px;
      margin-bottom: 14px;
      background: #dcfce7;
      color: #166534;
      font-size: 0.88rem;

      &.error {
        background: #fee2e2;
        color: #991b1b;
      }
    }
  `,
})
export class LicitacoesComponent implements OnInit {
  private readonly api = inject(LicitacoesApiService);

  readonly processos = signal<ProcessoLicitatorioDto[]>([]);
  readonly contratos = signal<ContratoDto[]>([]);
  readonly comissoes = signal<ComissaoDto[]>([]);
  readonly feedback = signal<string | null>(null);
  readonly feedbackErro = signal(false);

  private readonly hoje = new Date().toISOString().slice(0, 10);

  ngOnInit(): void {
    this.recarregar();
  }

  recarregar(): void {
    this.api.getProcessos().subscribe((d) => this.processos.set(d));
    this.api.getContratos().subscribe((d) => this.contratos.set(d));
    this.api.getComissoes().subscribe((d) => this.comissoes.set(d));
  }

  private avisar(msg: string, erro = false): void {
    this.feedback.set(msg);
    this.feedbackErro.set(erro);
  }

  julgar(p: ProcessoLicitatorioDto): void {
    this.api.julgarProcesso(p.id).subscribe({
      next: (res) => {
        this.avisar(res.resumo);
        this.recarregar();
      },
      error: (err) => this.avisar(err?.error?.error ?? 'Erro ao julgar processo.', true),
    });
  }

  exercerDesempate(p: ProcessoLicitatorioDto, credorId: string): void {
    const menor = Math.min(...p.propostas.map((x) => x.valorGlobalOfertado));
    const novoValor = Math.round((menor - 100) * 100) / 100;
    this.api.lanceDesempate(p.id, credorId, novoValor).subscribe({
      next: (res) => {
        this.avisar(res.message);
        this.recarregar();
      },
      error: (err) => this.avisar(err?.error?.error ?? 'Erro no lance de desempate.', true),
    });
  }

  homologar(p: ProcessoLicitatorioDto): void {
    this.api.homologarProcesso(p.id).subscribe({
      next: (res) => {
        this.avisar(res.message);
        this.recarregar();
      },
      error: (err) => this.avisar(err?.error?.error ?? 'Erro ao homologar.', true),
    });
  }

  baixarPncp(p: ProcessoLicitatorioDto): void {
    this.api.exportarPncp(p.id).subscribe({
      next: (payload) => {
        const blob = new Blob([JSON.stringify(payload, null, 2)], { type: 'application/json' });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `pncp-${p.numeroProcesso.replace(/[^a-zA-Z0-9]/g, '-')}.json`;
        a.click();
        URL.revokeObjectURL(url);
        this.avisar(`JSON PNCP do processo ${p.numeroProcesso} exportado!`);
      },
    });
  }

  gerarContrato(p: ProcessoLicitatorioDto): void {
    const num = `CT ${(this.contratos().length + 1).toString().padStart(3, '0')}/2026`;
    this.api
      .gerarContrato({
        processoId: p.id,
        numeroContrato: num,
        dataAssinatura: this.hoje,
        vigenciaInicio: this.hoje,
        vigenciaFim: '2027-12-01',
        valorOriginal: p.saldoAContratar,
        fiscalNome: 'Denise Moreira Bezerra',
        fiscalPortaria: 'Portaria nº 266/2026',
      })
      .subscribe({
        next: () => {
          this.avisar(`Contrato ${num} gerado com sucesso! Veja na aba Contratos.`);
          this.recarregar();
        },
        error: (err) => this.avisar(err?.error?.error ?? 'Erro ao gerar contrato.', true),
      });
  }

  solicitarEmpenho(c: ContratoDto): void {
    const parcela = Math.min(c.saldoAEmpenhar, Math.round((c.valorAtualizado / 12) * 100) / 100);
    this.api
      .solicitarEmpenho(c.id, {
        dataEmpenho: this.hoje,
        valor: parcela,
        historico: `Parcela mensal automática ref. ${c.numeroContrato}`,
      })
      .subscribe({
        next: (res) => {
          this.avisar(
            `Empenho ${res.numeroEmpenho} criado automaticamente na Contabilidade (Controle SIAFIC #${res.numeroControleContabil})!`,
          );
          this.recarregar();
        },
        error: (err) => this.avisar(err?.error?.error ?? 'Erro ao gerar empenho automático.', true),
      });
  }

  emitirOrdem(c: ContratoDto): void {
    const valor = Math.min(c.saldoAOrdenar, Math.round((c.valorAtualizado / 12) * 100) / 100);
    this.api
      .emitirOrdemFornecimento(c.id, {
        dataEmissao: this.hoje,
        valor,
        descricaoItens: 'Disponibilização mensal de licenças dos 5 módulos do Vortex GovSuite',
        localEntrega: 'Sede da Prefeitura Municipal de Pacajus/CE',
      })
      .subscribe({
        next: () => {
          this.avisar(`Ordem de Fornecimento emitida para o contrato ${c.numeroContrato}!`);
          this.recarregar();
        },
        error: (err) => this.avisar(err?.error?.error ?? 'Erro ao emitir ordem.', true),
      });
  }
}
