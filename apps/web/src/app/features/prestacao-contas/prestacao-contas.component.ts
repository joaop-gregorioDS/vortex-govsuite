import { CurrencyPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatTabsModule } from '@angular/material/tabs';

@Component({
  selector: 'app-prestacao-contas',
  standalone: true,
  imports: [
    FormsModule,
    CurrencyPipe,
    MatTabsModule,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
  ],
  template: `
    <div class="page-header">
      <div>
        <h1>Prestação de Contas &amp; Relatórios Fiscais</h1>
        <p class="subtitle">
          SICONFI (RREO / RGF), limites constitucionais (Educação 25% e Saúde 15%), Matriz de Saldos Contábeis (.xbrl), SIM/TCE-CE e críticas pré-remessa.
        </p>
      </div>
      <div class="btn-row">
        <button mat-flat-button (click)="baixarArquivo('/api/prestacao-contas/msc-xbrl', 'MSC-Municipio-Exemplo-2026-12.xbrl')">
          <mat-icon>code</mat-icon>
          Exportar MSC (.xbrl)
        </button>
        <button mat-stroked-button (click)="baixarArquivo('/api/prestacao-contas/sim-tce', 'SIM-TCE-CE-Municipio-Exemplo-2026-12.json')">
          <mat-icon>download</mat-icon>
          Remessa SIM / TCE-CE
        </button>
      </div>
    </div>

    <mat-tab-group>
      <!-- ABA 1: RREO & LIMITES -->
      <mat-tab label="RREO &amp; Saúde/Educação">
        <div class="tab-body">
          @if (rreo(); as r) {
            <div class="kpi-grid">
              <mat-card class="kpi-card">
                <div class="kpi-label">Receita Arrecadada</div>
                <div class="kpi-value">{{ r.balancoOrcamentario.receitaArrecadada | currency: 'BRL' }}</div>
                <div class="muted">Prevista: {{ r.balancoOrcamentario.receitaPrevista | currency: 'BRL' }}</div>
              </mat-card>
              <mat-card class="kpi-card">
                <div class="kpi-label">Despesa Empenhada</div>
                <div class="kpi-value">{{ r.balancoOrcamentario.despesaEmpenhada | currency: 'BRL' }}</div>
                <div class="muted">Liquidada: {{ r.balancoOrcamentario.despesaLiquidada | currency: 'BRL' }}</div>
              </mat-card>
              <mat-card class="kpi-card">
                <div class="kpi-label">Educação (Mínimo CF: 25%)</div>
                <div class="kpi-value">{{ r.limitesConstitucionais.educacao.percentualAplicado }}%</div>
                <div class="muted">Dotação: {{ r.limitesConstitucionais.educacao.dotacaoPrevista | currency: 'BRL' }}</div>
              </mat-card>
              <mat-card class="kpi-card">
                <div class="kpi-label">Saúde (Mínimo EC 29: 15%)</div>
                <div class="kpi-value">{{ r.limitesConstitucionais.saude.percentualAplicado }}%</div>
                <div class="muted">Dotação: {{ r.limitesConstitucionais.saude.dotacaoPrevista | currency: 'BRL' }}</div>
              </mat-card>
            </div>
          }
        </div>
      </mat-tab>

      <!-- ABA 2: RGF -->
      <mat-tab label="RGF (LRF)">
        <div class="tab-body">
          @if (rgf(); as g) {
            <div class="kpi-grid">
              <mat-card class="kpi-card">
                <div class="kpi-label">Receita Corrente Líquida (RCL)</div>
                <div class="kpi-value">{{ g.receitaCorrenteLiquida | currency: 'BRL' }}</div>
              </mat-card>
              <mat-card class="kpi-card">
                <div class="kpi-label">Despesa com Pessoal (Limite 54%)</div>
                <div class="kpi-value">{{ g.percentualPessoalRcl }}%</div>
                <span class="badge ok">{{ g.situacaoPessoal }}</span>
              </mat-card>
              <mat-card class="kpi-card">
                <div class="kpi-label">Disponibilidade de Caixa Bruta</div>
                <div class="kpi-value">{{ g.disponibilidadeCaixaBruta | currency: 'BRL' }}</div>
              </mat-card>
              <mat-card class="kpi-card">
                <div class="kpi-label">Restos a Pagar Inscritos</div>
                <div class="kpi-value">{{ g.obrigacoesRestosAPagar | currency: 'BRL' }}</div>
              </mat-card>
            </div>
          }
        </div>
      </mat-tab>

      <!-- ABA 3: CRÍTICAS PRÉ-REMESSA -->
      <mat-tab label="Críticas Pré-Remessa (TCE/CE)">
        <div class="tab-body">
          @if (criticas(); as cr) {
            <div class="status-row">
              <span class="badge" [class.ok]="cr.aptoParaRemessa" [class.warn]="!cr.aptoParaRemessa">
                {{ cr.aptoParaRemessa ? 'Apto para envio ao TCE/CE e SICONFI' : 'Pendências impeditivas detectadas' }}
              </span>
              <button mat-stroked-button (click)="carregarCriticas()">Reexecutar Auditoria</button>
            </div>

            <div class="table-wrap">
              <table class="gov-table">
                <thead>
                  <tr>
                    <th>Código</th>
                    <th>Regra de Validação</th>
                    <th>Status</th>
                    <th>Detalhe</th>
                  </tr>
                </thead>
                <tbody>
                  @for (item of cr.criticas; track item.codigo) {
                    <tr>
                      <td><code>{{ item.codigo }}</code></td>
                      <td><strong>{{ item.regra }}</strong></td>
                      <td>
                        <span class="badge" [class.ok]="item.status === 'OK'" [class.warn]="item.status !== 'OK'">
                          {{ item.status }}
                        </span>
                      </td>
                      <td>{{ item.detalhe }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </div>
      </mat-tab>

      <!-- ABA 4: INTEGRAÇÃO FOLHA CSV -->
      <mat-tab label="Integração Folha (CSV)">
        <div class="tab-body">
          <mat-card class="form-card">
            <h3>Validação Antecipada da Folha de Pagamento (TR 4.4.62–4.4.73)</h3>
            <mat-form-field appearance="outline" class="full">
              <mat-label>Arquivo CSV da Folha (Matricula;Nome;Cargo;Proventos;Descontos)</mat-label>
              <textarea matInput rows="5" [(ngModel)]="folhaCsv"></textarea>
            </mat-form-field>
            <div class="btn-row">
              <button mat-stroked-button (click)="carregarFolhaExemplo()">Carregar Folha de Exemplo</button>
              <button mat-flat-button (click)="validarFolha()">Validar e Antecipar Críticas TCE/CE</button>
            </div>
            @if (resFolha(); as rf) {
              <div class="folha-result">
                <strong>Competência {{ rf.competencia }}:</strong>
                {{ rf.servidoresProcessados }} servidores • Proventos: {{ rf.totalProventosOrcamentarios | currency: 'BRL' }} •
                Descontos: {{ rf.totalDescontos | currency: 'BRL' }} •
                Líquido: <strong>{{ rf.valorLiquidoFolha | currency: 'BRL' }}</strong> •
                <span class="badge" [class.ok]="rf.prontoParaLiquidacaoIntegral" [class.warn]="!rf.prontoParaLiquidacaoIntegral">
                  {{ rf.prontoParaLiquidacaoIntegral ? 'Pronto para Liquidação Integral' : 'Com Inconsistências' }}
                </span>
              </div>
            }
          </mat-card>
        </div>
      </mat-tab>
    </mat-tab-group>
  `,
  styles: `
    .tab-body { padding-top: 18px; display: flex; flex-direction: column; gap: 16px; }
    .btn-row { display: flex; gap: 10px; flex-wrap: wrap; }
    .status-row { display: flex; align-items: center; justify-content: space-between; gap: 12px; flex-wrap: wrap; }
    .muted { color: var(--mat-sys-on-surface-variant); font-size: 0.8rem; margin-top: 4px; }
    .form-card { padding: 20px !important; border-radius: 14px !important; border: 1px solid var(--mat-sys-outline-variant); h3 { margin: 0 0 12px; font-size: 1rem; } }
    .full { width: 100%; }
    .folha-result { margin-top: 14px; padding: 12px 14px; border-radius: 10px; background: var(--mat-sys-surface-container-low); font-size: 0.88rem; }
  `,
})
export class PrestacaoContasComponent implements OnInit {
  private readonly http = inject(HttpClient);

  readonly rreo = signal<any>(null);
  readonly rgf = signal<any>(null);
  readonly criticas = signal<any>(null);
  readonly resFolha = signal<any>(null);

  folhaCsv = '';

  ngOnInit(): void {
    this.http.get('/api/prestacao-contas/rreo').subscribe((d) => this.rreo.set(d));
    this.http.get('/api/prestacao-contas/rgf').subscribe((d) => this.rgf.set(d));
    this.carregarCriticas();
  }

  carregarCriticas(): void {
    this.http.get('/api/prestacao-contas/criticas').subscribe((d) => this.criticas.set(d));
  }

  baixarArquivo(url: string, filename: string): void {
    this.http.get(url, { responseType: 'blob' }).subscribe((blob) => {
      const objUrl = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = objUrl;
      a.download = filename;
      a.click();
      URL.revokeObjectURL(objUrl);
    });
  }

  carregarFolhaExemplo(): void {
    this.folhaCsv = `Matricula;Nome;Cargo;Proventos;Descontos
00101;Ana Paula Contadora;Contadora Municipal;8500.00;1620.50
00102;Carlos Eduardo Pregoeiro;Agente de Contratação;6200.00;1105.00
00103;Marcos Vinicius Almoxarife;Chefe de Almoxarifado;4100.00;590.20`;
  }

  validarFolha(): void {
    this.http
      .post('/api/prestacao-contas/importar-folha-csv', {
        conteudoCsv: this.folhaCsv,
        competencia: '12/2026',
      })
      .subscribe((res) => this.resFolha.set(res));
  }
}
