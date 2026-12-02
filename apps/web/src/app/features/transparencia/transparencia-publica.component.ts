import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatTabsModule } from '@angular/material/tabs';
import { RouterLink } from '@angular/router';
import {
  TransparenciaApiService,
  TransparenciaContratoDto,
  TransparenciaDespesaDto,
  TransparenciaLicitacaoDto,
  TransparenciaReceitaDto,
  TransparenciaResumoDto,
} from '../../core/api/transparencia-api.service';

@Component({
  selector: 'app-transparencia-publica',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    CurrencyPipe,
    DatePipe,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    MatTabsModule,
    MatFormFieldModule,
    MatInputModule,
  ],
  template: `
    <div class="portal-page" [class.high-contrast]="altoContraste()">
      <a class="skip-link" href="#conteudo-principal">Ir para o conteúdo principal</a>

      <div class="a11y-bar" role="region" aria-label="Acessibilidade eMAG">
        <div class="portal-inner a11y-inner">
          <span>Acessibilidade eMAG / WCAG • Acesso Livre (sem cadastro ou senha — TR 4.10.8)</span>
          <div class="a11y-actions">
            <button type="button" class="a11y-btn" (click)="altoContraste.set(!altoContraste())">
              {{ altoContraste() ? 'Contraste Normal' : 'Alto Contraste' }}
            </button>
            <a class="a11y-btn" href="/api/transparencia/dados-abertos/despesas?formato=csv" target="_blank">
              Dados Abertos CSV
            </a>
            <a class="a11y-btn" href="/api/transparencia/dados-abertos/despesas?formato=json" target="_blank">
              Dados Abertos JSON
            </a>
          </div>
        </div>
      </div>

      <header class="portal-header">
        <div class="portal-inner header-inner">
          <div>
            <div class="portal-kicker">Portal da Transparência Pública • Tempo Real</div>
            <h1>{{ resumo()?.entidade ?? 'Prefeitura Municipal de Pacajus/CE' }}</h1>
            <p>
              Lei nº 12.527/2011 (LAI) • LC nº 131/2009 • Decreto nº 7.185/2010 •
              Proteção de Dados Pessoais (LGPD — CPFs mascarados)
            </p>
          </div>
          <a mat-flat-button routerLink="/login">
            <mat-icon>lock</mat-icon>
            Área do Servidor
          </a>
        </div>
      </header>

      <main id="conteudo-principal" class="portal-inner portal-main">
        @if (resumo(); as r) {
          <div class="kpi-grid">
            <mat-card class="kpi-card">
              <div class="kpi-label">Orçamento Autorizado ({{ r.exercicio }})</div>
              <div class="kpi-value">{{ r.orcamentoAutorizado | currency: 'BRL' }}</div>
            </mat-card>
            <mat-card class="kpi-card">
              <div class="kpi-label">Despesa Empenhada</div>
              <div class="kpi-value">{{ r.totalEmpenhado | currency: 'BRL' }}</div>
              <div class="muted">Liquidado: {{ r.totalLiquidado | currency: 'BRL' }} • Pago: {{ r.totalPago | currency: 'BRL' }}</div>
            </mat-card>
            <mat-card class="kpi-card">
              <div class="kpi-label">Receita Arrecadada</div>
              <div class="kpi-value">{{ r.receitaArrecadada | currency: 'BRL' }}</div>
              <div class="muted">Prevista LOA: {{ r.receitaPrevista | currency: 'BRL' }}</div>
            </mat-card>
            <mat-card class="kpi-card">
              <div class="kpi-label">Licitações / Contratos</div>
              <div class="kpi-value">{{ r.qtdLicitacoes }} / {{ r.qtdContratos }}</div>
              <div class="muted">Atualizado: {{ r.atualizadoEm | date: 'dd/MM/yyyy HH:mm' }}</div>
            </mat-card>
          </div>
        }

        <mat-tab-group>
          <!-- DESPESAS -->
          <mat-tab label="Despesas (Empenho / Liquidação / Pagamento)">
            <div class="tab-body">
              <div class="toolbar-row">
                <mat-form-field appearance="outline" class="search-field">
                  <mat-label>Pesquisar por credor, histórico ou processo licitatório</mat-label>
                  <input matInput [(ngModel)]="buscaDespesa" (keyup.enter)="carregarDespesas()" />
                  <mat-icon matSuffix>search</mat-icon>
                </mat-form-field>
                <button mat-flat-button (click)="carregarDespesas()">Filtrar</button>
                <a mat-stroked-button href="/api/transparencia/dados-abertos/despesas?formato=csv" target="_blank">
                  <mat-icon>download</mat-icon> CSV
                </a>
                <a mat-stroked-button href="/api/transparencia/dados-abertos/despesas?formato=json" target="_blank">
                  <mat-icon>code</mat-icon> JSON
                </a>
              </div>

              <div class="table-wrap">
                <table class="gov-table">
                  <thead>
                    <tr>
                      <th>Empenho / Data</th>
                      <th>Credor / CPF-CNPJ (LGPD)</th>
                      <th>Classificação / Processo</th>
                      <th>Empenhado</th>
                      <th>Liquidado</th>
                      <th>Pago</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (d of despesas(); track d.id) {
                      <tr>
                        <td>
                          <strong>{{ d.numeroEmpenho }}</strong>
                          <div class="muted">{{ d.dataEmpenho }} • {{ d.status }}</div>
                        </td>
                        <td>
                          <strong>{{ d.credor }}</strong>
                          <div class="muted"><code>{{ d.documentoCredor }}</code></div>
                          <div class="muted">{{ d.historico }}</div>
                        </td>
                        <td>
                          <div>{{ d.unidadeOrcamentaria }}</div>
                          <div class="muted">{{ d.naturezaDespesa }} • {{ d.processoLicitatorio }}</div>
                        </td>
                        <td>{{ d.valorEmpenhado | currency: 'BRL' }}</td>
                        <td>{{ d.valorLiquidado | currency: 'BRL' }}</td>
                        <td><strong>{{ d.valorPago | currency: 'BRL' }}</strong></td>
                      </tr>
                    } @empty {
                      <tr><td colspan="6" class="muted">Nenhuma despesa encontrada.</td></tr>
                    }
                  </tbody>
                </table>
              </div>
            </div>
          </mat-tab>

          <!-- RECEITAS -->
          <mat-tab label="Receitas Públicas">
            <div class="tab-body">
              <div class="toolbar-row">
                <span class="spacer"></span>
                <a mat-stroked-button href="/api/transparencia/dados-abertos/receitas?formato=csv" target="_blank">
                  <mat-icon>download</mat-icon> Baixar Receitas CSV
                </a>
              </div>
              <div class="table-wrap">
                <table class="gov-table">
                  <thead>
                    <tr>
                      <th>Natureza da Receita</th>
                      <th>Fonte de Recurso</th>
                      <th>Previsão LOA</th>
                      <th>Arrecadado</th>
                      <th>% Realizado</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (r of receitas(); track r.id) {
                      <tr>
                        <td>
                          <code>{{ r.codigoNatureza }}</code>
                          <div><strong>{{ r.descricaoNatureza }}</strong></div>
                        </td>
                        <td>{{ r.fonteRecurso }}</td>
                        <td>{{ r.valorPrevisto | currency: 'BRL' }}</td>
                        <td><strong>{{ r.valorArrecadado | currency: 'BRL' }}</strong></td>
                        <td><span class="badge primary">{{ r.percentualRealizado }}%</span></td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            </div>
          </mat-tab>

          <!-- LICITAÇÕES -->
          <mat-tab label="Licitações">
            <div class="tab-body">
              <div class="table-wrap">
                <table class="gov-table">
                  <thead>
                    <tr>
                      <th>Processo / Modalidade</th>
                      <th>Objeto</th>
                      <th>Estimado</th>
                      <th>Homologado</th>
                      <th>Vencedor / Status</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (l of licitacoes(); track l.id) {
                      <tr>
                        <td>
                          <strong>{{ l.numeroProcesso }}</strong>
                          <div class="muted">{{ l.modalidade }} • {{ l.dataAbertura }}</div>
                        </td>
                        <td>{{ l.objeto }}</td>
                        <td>{{ l.valorEstimadoTotal | currency: 'BRL' }}</td>
                        <td><strong>{{ l.valorHomologadoTotal | currency: 'BRL' }}</strong></td>
                        <td>
                          <div>{{ l.vencedor }}</div>
                          <span class="badge primary">{{ l.status }}</span>
                        </td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            </div>
          </mat-tab>

          <!-- CONTRATOS -->
          <mat-tab label="Contratos">
            <div class="tab-body">
              <div class="table-wrap">
                <table class="gov-table">
                  <thead>
                    <tr>
                      <th>Contrato / Processo</th>
                      <th>Contratado / Objeto</th>
                      <th>Vigência / Fiscal</th>
                      <th>Valor Atualizado</th>
                      <th>Empenhado</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (c of contratos(); track c.id) {
                      <tr>
                        <td>
                          <strong>{{ c.numeroContrato }}</strong>
                          <div class="muted">{{ c.processo }} • {{ c.status }}</div>
                        </td>
                        <td>
                          <strong>{{ c.credor }}</strong>
                          <div class="muted">{{ c.objeto }}</div>
                        </td>
                        <td>
                          <div>{{ c.vigenciaInicio }} a {{ c.vigenciaFim }}</div>
                          <div class="muted">Fiscal: {{ c.fiscalNome ?? '—' }}</div>
                        </td>
                        <td><strong>{{ c.valorAtualizado | currency: 'BRL' }}</strong></td>
                        <td>{{ c.valorEmpenhado | currency: 'BRL' }}</td>
                      </tr>
                    } @empty {
                      <tr><td colspan="5" class="muted">Nenhum contrato publicado ainda neste exercício.</td></tr>
                    }
                  </tbody>
                </table>
              </div>
            </div>
          </mat-tab>
        </mat-tab-group>

        @if (resumo(); as r) {
          <footer class="portal-footer">
            <span>{{ r.rodapeSiafic }}</span>
            <span>Ambiente de Demonstração • Dados fictícios para avaliação do PE 057/2026</span>
          </footer>
        }
      </main>
    </div>
  `,
  styles: `
    .portal-page { min-height: 100vh; background: var(--mat-sys-surface); }
    .portal-page.high-contrast { filter: contrast(1.25); }
    .skip-link { position: absolute; left: -9999px; &:focus { left: 12px; top: 8px; z-index: 100; background: #000; color: #fff; padding: 8px 12px; border-radius: 6px; } }
    .portal-inner { max-width: 1240px; margin: 0 auto; padding-left: 24px; padding-right: 24px; }
    .a11y-bar { background: #0b1f3a; color: #e2e8f0; font-size: 0.78rem; padding: 8px 0; }
    .a11y-inner { display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; gap: 10px; }
    .a11y-actions { display: flex; gap: 8px; flex-wrap: wrap; }
    .a11y-btn { background: rgba(255,255,255,0.12); color: #fff; border: 1px solid rgba(255,255,255,0.22); border-radius: 6px; padding: 3px 10px; font-size: 0.76rem; cursor: pointer; text-decoration: none; }
    .portal-header { background: linear-gradient(135deg, #003e7e 0%, #0066a4 60%, #0092b8 100%); color: #fff; padding: 28px 0; }
    .header-inner { display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; gap: 18px; h1 { margin: 4px 0; font-size: 1.7rem; } p { margin: 0; opacity: 0.92; font-size: 0.86rem; } }
    .portal-kicker { font-size: 0.75rem; font-weight: 700; letter-spacing: 0.06em; text-transform: uppercase; opacity: 0.85; }
    .portal-main { padding-top: 24px; padding-bottom: 40px; }
    .tab-body { padding-top: 18px; display: flex; flex-direction: column; gap: 14px; }
    .toolbar-row { display: flex; gap: 10px; align-items: center; flex-wrap: wrap; }
    .search-field { flex: 1; min-width: 280px; }
    .spacer { flex: 1; }
    .muted { color: var(--mat-sys-on-surface-variant); font-size: 0.78rem; }
    .portal-footer { margin-top: 28px; padding-top: 14px; border-top: 1px solid var(--mat-sys-outline-variant); display: flex; justify-content: space-between; flex-wrap: wrap; gap: 8px; font-size: 0.78rem; color: var(--mat-sys-on-surface-variant); }
  `,
})
export class TransparenciaPublicaComponent implements OnInit {
  private readonly api = inject(TransparenciaApiService);

  readonly resumo = signal<TransparenciaResumoDto | null>(null);
  readonly despesas = signal<TransparenciaDespesaDto[]>([]);
  readonly receitas = signal<TransparenciaReceitaDto[]>([]);
  readonly licitacoes = signal<TransparenciaLicitacaoDto[]>([]);
  readonly contratos = signal<TransparenciaContratoDto[]>([]);
  readonly altoContraste = signal(false);

  buscaDespesa = '';

  ngOnInit(): void {
    this.api.getResumo().subscribe((d) => this.resumo.set(d));
    this.carregarDespesas();
    this.api.getReceitas().subscribe((d) => this.receitas.set(d));
    this.api.getLicitacoes().subscribe((d) => this.licitacoes.set(d));
    this.api.getContratos().subscribe((d) => this.contratos.set(d));
  }

  carregarDespesas(): void {
    this.api.getDespesas(this.buscaDespesa).subscribe((d) => this.despesas.set(d));
  }
}
