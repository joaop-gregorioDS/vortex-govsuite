import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTabsModule } from '@angular/material/tabs';
import {
  BalanceteDto,
  ContaBancariaDto,
  ContabilidadeApiService,
  DotacaoDto,
  EmpenhoDto,
  LancamentoDto,
} from '../../core/api/contabilidade-api.service';
import { CredorDto, GovApiService } from '../../core/api/gov-api.service';

@Component({
  selector: 'app-contabilidade',
  standalone: true,
  imports: [
    FormsModule,
    CurrencyPipe,
    DatePipe,
    MatTabsModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatIconModule,
  ],
  template: `
    <div class="page-header">
      <div>
        <h1>Orçamento e Contabilidade (SIAFIC)</h1>
        <p class="subtitle">
          Execução orçamentária e financeira com partidas dobradas imutáveis (Decreto 10.540/2020), estorno, tesouraria OFX e balancete PCASP.
        </p>
      </div>
      <button mat-stroked-button (click)="recarregarTudo()">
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
      <!-- ABA 1: LOA E DOTAÇÕES -->
      <mat-tab label="LOA & Dotações">
        <div class="tab-body">
          <div class="table-wrap">
            <table class="gov-table">
              <thead>
                <tr>
                  <th>Cód.</th>
                  <th>Unidade / Natureza / Fonte</th>
                  <th>Inicial</th>
                  <th>Suplementado</th>
                  <th>Atualizado</th>
                  <th>Empenhado</th>
                  <th>Saldo Disponível</th>
                </tr>
              </thead>
              <tbody>
                @for (d of dotacoes(); track d.id) {
                  <tr>
                    <td><code>{{ d.codigoReduzido }}</code></td>
                    <td>
                      <strong>{{ d.unidade }}</strong>
                      <div class="muted">{{ d.natureza }} • Fonte {{ d.fonte }}</div>
                    </td>
                    <td>{{ d.valorInicial | currency: 'BRL' }}</td>
                    <td>{{ d.valorSuplementado | currency: 'BRL' }}</td>
                    <td><strong>{{ d.valorAtualizado | currency: 'BRL' }}</strong></td>
                    <td>{{ d.valorEmpenhado | currency: 'BRL' }}</td>
                    <td><span class="badge ok">{{ d.saldoDisponivel | currency: 'BRL' }}</span></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <mat-card class="form-card">
            <h3>Abrir Crédito Adicional (TR 4.5.7)</h3>
            <div class="form-grid">
              <mat-form-field appearance="outline">
                <mat-label>Dotação</mat-label>
                <mat-select [(ngModel)]="creditoForm.dotacaoId">
                  @for (d of dotacoes(); track d.id) {
                    <mat-option [value]="d.id">{{ d.codigoReduzido }} — {{ d.natureza }}</mat-option>
                  }
                </mat-select>
              </mat-form-field>

              <mat-form-field appearance="outline">
                <mat-label>Ato Autorizativo (Decreto/Lei)</mat-label>
                <input matInput [(ngModel)]="creditoForm.atoAutorizativo" placeholder="Decreto nº 015/2026" />
              </mat-form-field>

              <mat-form-field appearance="outline">
                <mat-label>Valor (R$)</mat-label>
                <input matInput type="number" [(ngModel)]="creditoForm.valor" />
              </mat-form-field>

              <mat-form-field appearance="outline">
                <mat-label>Justificativa</mat-label>
                <input matInput [(ngModel)]="creditoForm.justificativa" />
              </mat-form-field>
            </div>
            <button mat-flat-button (click)="abrirCredito()">Registrar Crédito Adicional</button>
          </mat-card>
        </div>
      </mat-tab>

      <!-- ABA 2: EXECUÇÃO DA DESPESA -->
      <mat-tab label="Empenhos, Liquidação & Pagamento">
        <div class="tab-body">
          <mat-card class="form-card">
            <h3>Emitir Novo Empenho</h3>
            <div class="form-grid">
              <mat-form-field appearance="outline">
                <mat-label>Dotação Orçamentária</mat-label>
                <mat-select [(ngModel)]="empenhoForm.dotacaoId">
                  @for (d of dotacoes(); track d.id) {
                    <mat-option [value]="d.id">
                      {{ d.codigoReduzido }} — {{ d.natureza }} (Saldo: {{ d.saldoDisponivel | currency: 'BRL' }})
                    </mat-option>
                  }
                </mat-select>
              </mat-form-field>

              <mat-form-field appearance="outline">
                <mat-label>Credor / Fornecedor</mat-label>
                <mat-select [(ngModel)]="empenhoForm.credorId">
                  @for (c of credores(); track c.id) {
                    <mat-option [value]="c.id">{{ c.razaoSocial }}</mat-option>
                  }
                </mat-select>
              </mat-form-field>

              <mat-form-field appearance="outline">
                <mat-label>Valor (R$)</mat-label>
                <input matInput type="number" [(ngModel)]="empenhoForm.valor" />
              </mat-form-field>

              <mat-form-field appearance="outline">
                <mat-label>Processo Licitatório (opcional)</mat-label>
                <input matInput [(ngModel)]="empenhoForm.numeroProcessoLicitatorio" placeholder="PE 012/2026" />
              </mat-form-field>

              <mat-form-field appearance="outline" class="span-2">
                <mat-label>Histórico do Empenho</mat-label>
                <input matInput [(ngModel)]="empenhoForm.historico" />
              </mat-form-field>
            </div>
            <button mat-flat-button (click)="emitirEmpenho()">Emitir Empenho e Contabilizar</button>
          </mat-card>

          <div class="table-wrap">
            <table class="gov-table">
              <thead>
                <tr>
                  <th>Empenho</th>
                  <th>Credor / Histórico</th>
                  <th>Valor Líquido</th>
                  <th>Liquidado</th>
                  <th>Pago</th>
                  <th>Status</th>
                  <th>Ações</th>
                </tr>
              </thead>
              <tbody>
                @for (e of empenhos(); track e.id) {
                  <tr>
                    <td>
                      <strong>{{ e.numeroFormatado }}</strong>
                      <div class="muted">{{ e.dataEmpenho }}</div>
                    </td>
                    <td>
                      <strong>{{ e.credor }}</strong>
                      <div class="muted">{{ e.historico }}</div>
                    </td>
                    <td>{{ e.valorLiquido | currency: 'BRL' }}</td>
                    <td>{{ e.valorLiquidado | currency: 'BRL' }}</td>
                    <td>{{ e.valorPago | currency: 'BRL' }}</td>
                    <td><span class="badge primary">{{ e.status }}</span></td>
                    <td class="actions-cell">
                      @if (e.saldoALiquidar > 0) {
                        <button mat-stroked-button (click)="liquidarTotal(e)">Liquidar</button>
                      }
                      @if (e.saldoAPagar > 0) {
                        <button mat-flat-button (click)="pagarTotal(e)">Pagar</button>
                      }
                    </td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="7" class="muted">Nenhum empenho emitido neste exercício. Emita o primeiro acima!</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>
      </mat-tab>

      <!-- ABA 3: TESOURARIA & OFX -->
      <mat-tab label="Tesouraria & Conciliação OFX">
        <div class="tab-body">
          <div class="kpi-grid">
            @for (c of contasBancarias(); track c.id) {
              <mat-card class="kpi-card">
                <div class="kpi-label">{{ c.nomeBanco }} • Ag {{ c.agencia }} / Cc {{ c.numeroConta }}</div>
                <div class="kpi-value">{{ c.saldoAtual | currency: 'BRL' }}</div>
                <div class="muted">{{ c.descricao }}</div>
              </mat-card>
            }
          </div>

          <mat-card class="form-card">
            <h3>Importar Extrato Bancário (.OFX) — TR 4.4.27 e 4.4.28</h3>
            <div class="form-grid">
              <mat-form-field appearance="outline">
                <mat-label>Conta Bancária</mat-label>
                <mat-select [(ngModel)]="ofxContaId">
                  @for (c of contasBancarias(); track c.id) {
                    <mat-option [value]="c.id">{{ c.descricao }}</mat-option>
                  }
                </mat-select>
              </mat-form-field>
            </div>
            <mat-form-field appearance="outline" class="full-width">
              <mat-label>Conteúdo do arquivo .OFX</mat-label>
              <textarea matInput rows="6" [(ngModel)]="ofxTexto"></textarea>
            </mat-form-field>
            <div class="btn-row">
              <button mat-stroked-button type="button" (click)="carregarOfxExemplo()">
                Carregar OFX de Exemplo (FPM)
              </button>
              <button mat-flat-button type="button" (click)="importarOfx()">
                Importar e Conciliar OFX
              </button>
            </div>
          </mat-card>
        </div>
      </mat-tab>

      <!-- ABA 4: LIVRO DIÁRIO (IMUTÁVEL + ESTORNO) -->
      <mat-tab label="Livro Diário (SIAFIC)">
        <div class="tab-body">
          @for (l of lancamentos(); track l.id) {
            <mat-card class="lanc-card">
              <div class="lanc-head">
                <div>
                  <code>#{{ l.numeroControle }}</code>
                  <span class="badge" [class.warn]="l.ehEstorno" [class.primary]="!l.ehEstorno">{{ l.eventoCodigo }}</span>
                  <strong>{{ l.dataLancamento }}</strong>
                  <span class="muted">• CPF: {{ l.createdByCpf ?? 'SISTEMA' }}</span>
                </div>
                @if (!l.ehEstorno) {
                  <button mat-stroked-button (click)="estornar(l)">Estornar (SIAFIC)</button>
                }
              </div>
              <p class="lanc-hist">{{ l.historico }}</p>
              <div class="partidas-list">
                @for (p of l.partidas; track p.id) {
                  <div class="partida-row">
                    <span class="badge" [class.ok]="p.natureza === 'D'">{{ p.natureza }}</span>
                    <code>{{ p.contaCodigo }}</code>
                    <span>{{ p.contaTitulo }}</span>
                    <strong class="valor-col">{{ p.valor | currency: 'BRL' }}</strong>
                  </div>
                }
              </div>
              <div class="muted small-foot">{{ l.sistemaIdentificacao }}</div>
            </mat-card>
          }
        </div>
      </mat-tab>

      <!-- ABA 5: BALANCETE -->
      <mat-tab label="Balancete PCASP">
        <div class="tab-body">
          @if (balancete(); as b) {
            <div class="toolbar-row">
              <span class="badge" [class.ok]="b.balanceado" [class.warn]="!b.balanceado">
                {{ b.balanceado ? 'Partidas Dobradas Balanceadas (D = C)' : 'Divergência Contábil' }}
              </span>
              <span>Total Débitos: <strong>{{ b.totalDebitos | currency: 'BRL' }}</strong></span>
              <span>Total Créditos: <strong>{{ b.totalCreditos | currency: 'BRL' }}</strong></span>
              <span class="spacer"></span>
              <button mat-stroked-button (click)="exportarBalanceteCsv(b)">
                <mat-icon>download</mat-icon>
                Exportar CSV
              </button>
            </div>

            <div class="table-wrap">
              <table class="gov-table">
                <thead>
                  <tr>
                    <th>Código PCASP</th>
                    <th>Conta</th>
                    <th>Subsistema</th>
                    <th>Total Débitos</th>
                    <th>Total Créditos</th>
                    <th>Saldo Final</th>
                  </tr>
                </thead>
                <tbody>
                  @for (c of b.contas; track c.contaId) {
                    <tr>
                      <td><code>{{ c.codigo }}</code></td>
                      <td>{{ c.titulo }}</td>
                      <td>{{ c.subsistema }}</td>
                      <td>{{ c.totalDebitos | currency: 'BRL' }}</td>
                      <td>{{ c.totalCreditos | currency: 'BRL' }}</td>
                      <td><strong>{{ c.saldoFinal | currency: 'BRL' }}</strong></td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <div class="muted">Gerado em {{ b.geradoEm | date: 'dd/MM/yyyy HH:mm:ss' }} • {{ b.rodapeSiafic }}</div>
          }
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

    .form-card {
      padding: 20px !important;
      border-radius: 14px !important;
      border: 1px solid var(--mat-sys-outline-variant);

      h3 {
        margin: 0 0 14px;
        font-size: 1rem;
      }
    }

    .form-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
      gap: 12px;
      margin-bottom: 10px;
    }

    .span-2 {
      grid-column: span 2;
    }

    .full-width {
      width: 100%;
    }

    .btn-row {
      display: flex;
      gap: 10px;
      flex-wrap: wrap;
    }

    .actions-cell {
      display: flex;
      gap: 6px;
    }

    .muted {
      color: var(--mat-sys-on-surface-variant);
      font-size: 0.8rem;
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

    .lanc-card {
      padding: 16px !important;
      border-radius: 12px !important;
      border: 1px solid var(--mat-sys-outline-variant);
    }

    .lanc-head {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 8px;

      > div {
        display: flex;
        align-items: center;
        gap: 8px;
        flex-wrap: wrap;
      }
    }

    .lanc-hist {
      margin: 10px 0;
      font-size: 0.9rem;
    }

    .partidas-list {
      display: flex;
      flex-direction: column;
      gap: 6px;
      padding: 10px 12px;
      border-radius: 8px;
      background: var(--mat-sys-surface-container-low);
    }

    .partida-row {
      display: grid;
      grid-template-columns: 36px 140px 1fr auto;
      gap: 10px;
      align-items: center;
      font-size: 0.84rem;
    }

    .small-foot {
      margin-top: 8px;
      font-size: 0.72rem;
      text-align: right;
    }

    .toolbar-row {
      display: flex;
      align-items: center;
      gap: 16px;
      flex-wrap: wrap;
    }

    .spacer {
      flex: 1;
    }
  `,
})
export class ContabilidadeComponent implements OnInit {
  private readonly api = inject(ContabilidadeApiService);
  private readonly cadApi = inject(GovApiService);

  readonly dotacoes = signal<DotacaoDto[]>([]);
  readonly credores = signal<CredorDto[]>([]);
  readonly empenhos = signal<EmpenhoDto[]>([]);
  readonly contasBancarias = signal<ContaBancariaDto[]>([]);
  readonly lancamentos = signal<LancamentoDto[]>([]);
  readonly balancete = signal<BalanceteDto | null>(null);

  readonly feedback = signal<string | null>(null);
  readonly feedbackErro = signal(false);

  private readonly hoje = new Date().toISOString().slice(0, 10);

  creditoForm = {
    dotacaoId: '',
    tipo: 1,
    atoAutorizativo: 'Decreto Municipal nº 042/2026',
    dataAto: this.hoje,
    valor: 50000,
    justificativa: 'Reforço de dotação para modernização de TIC',
  };

  empenhoForm = {
    dotacaoId: '',
    credorId: '',
    tipo: 1,
    dataEmpenho: this.hoje,
    valor: 10002.52,
    historico: 'Licença mensal de uso do sistema integrado de gestão pública (PE 012/2026)',
    numeroProcessoLicitatorio: 'PE 012/2026',
    modalidadeLicitacao: 'Pregão Eletrônico',
  };

  ofxContaId = '';
  ofxTexto = '';

  ngOnInit(): void {
    this.recarregarTudo();
    this.cadApi.getCredores().subscribe((res) => {
      this.credores.set(res.items);
      if (res.items.length > 0 && !this.empenhoForm.credorId) {
        this.empenhoForm.credorId = res.items[0].id;
      }
    });
  }

  recarregarTudo(): void {
    this.api.getDotacoes().subscribe((d) => {
      this.dotacoes.set(d);
      if (d.length > 0) {
        if (!this.creditoForm.dotacaoId) this.creditoForm.dotacaoId = d[0].id;
        if (!this.empenhoForm.dotacaoId) this.empenhoForm.dotacaoId = d[0].id;
      }
    });
    this.api.getEmpenhos().subscribe((e) => this.empenhos.set(e));
    this.api.getContasBancarias().subscribe((c) => {
      this.contasBancarias.set(c);
      if (c.length > 0 && !this.ofxContaId) this.ofxContaId = c[0].id;
    });
    this.api.getLancamentos().subscribe((res) => this.lancamentos.set(res.items));
    this.api.getBalancete().subscribe((b) => this.balancete.set(b));
  }

  private avisar(msg: string, erro = false): void {
    this.feedback.set(msg);
    this.feedbackErro.set(erro);
  }

  abrirCredito(): void {
    this.api.abrirCreditoAdicional(this.creditoForm).subscribe({
      next: () => {
        this.avisar('Crédito adicional aberto e contabilizado em partidas dobradas!');
        this.recarregarTudo();
      },
      error: (err) => this.avisar(err?.error?.error ?? 'Erro ao abrir crédito adicional.', true),
    });
  }

  emitirEmpenho(): void {
    this.api.emitirEmpenho(this.empenhoForm).subscribe({
      next: () => {
        this.avisar('Empenho emitido e contabilizado no SIAFIC!');
        this.recarregarTudo();
      },
      error: (err) => this.avisar(err?.error?.error ?? 'Erro ao emitir empenho.', true),
    });
  }

  liquidarTotal(e: EmpenhoDto): void {
    this.api
      .liquidarEmpenho(e.id, {
        valor: e.saldoALiquidar,
        dataLiquidacao: this.hoje,
        numeroDocumentoFiscal: `NF-${e.numero}2026`,
        historico: `Liquidação referente ao empenho ${e.numeroFormatado}`,
      })
      .subscribe({
        next: () => {
          this.avisar(`Empenho ${e.numeroFormatado} liquidado e contabilizado!`);
          this.recarregarTudo();
        },
        error: (err) => this.avisar(err?.error?.error ?? 'Erro ao liquidar.', true),
      });
  }

  pagarTotal(e: EmpenhoDto): void {
    const conta = this.contasBancarias()[0];
    if (!conta) return;
    const retencao = Math.round(e.saldoAPagar * 0.05 * 100) / 100; // 5% ISS simulado
    this.api
      .pagarEmpenho(e.id, {
        contaBancariaId: conta.id,
        dataPagamento: this.hoje,
        valorBruto: e.saldoAPagar,
        valorRetencoes: retencao,
        descricaoRetencoes: 'ISS 5% retido na fonte',
        historico: `Pagamento ordem bancária referente ao empenho ${e.numeroFormatado}`,
      })
      .subscribe({
        next: () => {
          this.avisar(`Pagamento do empenho ${e.numeroFormatado} concluído (com retenção de ISS 5%)!`);
          this.recarregarTudo();
        },
        error: (err) => this.avisar(err?.error?.error ?? 'Erro ao pagar.', true),
      });
  }

  carregarOfxExemplo(): void {
    const dt = this.hoje.replaceAll('-', '') + '120000';
    const idUnico = 'FPM-' + Date.now().toString().slice(-6);
    this.ofxTexto = `<OFX>
  <BANKMSGSRSV1>
    <STMTTRNRS>
      <STMTRS>
        <BANKTRANLIST>
          <STMTTRN>
            <TRNTYPE>CREDIT
            <DTPOSTED>${dt}
            <TRNAMT>85400.00
            <FITID>${idUnico}
            <MEMO>REPASSE FPM - COTA PARTE MUNICIPAL
          </STMTTRN>
        </BANKTRANLIST>
      </STMTRS>
    </STMTTRNRS>
  </BANKMSGSRSV1>
</OFX>`;
  }

  importarOfx(): void {
    if (!this.ofxContaId || !this.ofxTexto.trim()) {
      this.avisar('Selecione a conta e informe o conteúdo OFX.', true);
      return;
    }
    this.api.importarOfx(this.ofxContaId, this.ofxTexto).subscribe({
      next: (res) => {
        this.avisar(`OFX processado: ${res.importados} importado(s), ${res.ignorados} duplicado(s) ignorado(s).`);
        this.recarregarTudo();
      },
      error: (err) => this.avisar(err?.error?.error ?? 'Erro ao importar OFX.', true),
    });
  }

  estornar(l: LancamentoDto): void {
    this.api.estornarLancamento(l.id, this.hoje, 'Estorno solicitado via Livro Diário SIAFIC').subscribe({
      next: () => {
        this.avisar(`Lançamento #${l.numeroControle} estornado por novo registro (original preservado).`);
        this.recarregarTudo();
      },
      error: (err) => this.avisar(err?.error?.error ?? 'Erro ao estornar lançamento.', true),
    });
  }

  exportarBalanceteCsv(b: BalanceteDto): void {
    const linhas = [
      'Codigo;Conta;Subsistema;Debitos;Creditos;SaldoFinal',
      ...b.contas.map((c) => `${c.codigo};"${c.titulo}";${c.subsistema ?? ''};${c.totalDebitos};${c.totalCreditos};${c.saldoFinal}`),
    ];
    const blob = new Blob([linhas.join('\n')], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `balancete-municipio-exemplo-${b.exercicio}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  }
}
