import { CurrencyPipe } from '@angular/common';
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
  AlmoxarifadoLocalDto,
  AlmoxarifadoPatrimonioApiService,
  CurvaAbcDto,
  MaterialDto,
} from '../../core/api/almoxarifado-patrimonio-api.service';

@Component({
  selector: 'app-almoxarifado',
  standalone: true,
  imports: [
    FormsModule,
    CurrencyPipe,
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
        <h1>Almoxarifado</h1>
        <p class="subtitle">
          Custo médio ponderado, centros de custo, controle de inventário com bloqueio (TR 4.9.16), Curva ABC e contabilização automática.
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

    <div class="kpi-grid">
      @for (l of locais(); track l.id) {
        <mat-card class="kpi-card">
          <div class="kpi-label">{{ l.codigo }} • {{ l.nome }}</div>
          <div class="inv-row">
            <span class="badge" [class.warn]="l.inventarioAberto" [class.ok]="!l.inventarioAberto">
              {{ l.inventarioAberto ? 'Inventário Aberto (Bloqueado)' : 'Operação Normal' }}
            </span>
            <button mat-stroked-button (click)="toggleInventario(l)">
              {{ l.inventarioAberto ? 'Fechar Inventário' : 'Abrir Inventário' }}
            </button>
          </div>
        </mat-card>
      }
    </div>

    <mat-tab-group>
      <mat-tab label="Estoque & Movimentações">
        <div class="tab-body">
          <div class="two-col">
            <mat-card class="form-card">
              <h3>Registrar Entrada (Compra)</h3>
              <mat-form-field appearance="outline" class="full">
                <mat-label>Material</mat-label>
                <mat-select [(ngModel)]="entrada.materialId">
                  @for (m of materiais(); track m.id) {
                    <mat-option [value]="m.id">{{ m.codigo }} — {{ m.descricao }}</mat-option>
                  }
                </mat-select>
              </mat-form-field>
              <div class="row-2">
                <mat-form-field appearance="outline">
                  <mat-label>Quantidade</mat-label>
                  <input matInput type="number" [(ngModel)]="entrada.quantidade" />
                </mat-form-field>
                <mat-form-field appearance="outline">
                  <mat-label>Valor Unit. (R$)</mat-label>
                  <input matInput type="number" [(ngModel)]="entrada.valorUnitario" />
                </mat-form-field>
              </div>
              <mat-form-field appearance="outline" class="full">
                <mat-label>Documento (NF / Ordem de Fornecimento)</mat-label>
                <input matInput [(ngModel)]="entrada.documentoReferencia" />
              </mat-form-field>
              <button mat-flat-button (click)="lancarEntrada()">Registrar Entrada e Contabilizar</button>
            </mat-card>

            <mat-card class="form-card">
              <h3>Atender Requisição (Centro de Custo)</h3>
              <mat-form-field appearance="outline" class="full">
                <mat-label>Material</mat-label>
                <mat-select [(ngModel)]="req.materialId">
                  @for (m of materiais(); track m.id) {
                    <mat-option [value]="m.id">{{ m.codigo }} — {{ m.descricao }} (Disp: {{ m.quantidadeAtual }})</mat-option>
                  }
                </mat-select>
              </mat-form-field>
              <div class="row-2">
                <mat-form-field appearance="outline">
                  <mat-label>Quantidade</mat-label>
                  <input matInput type="number" [(ngModel)]="req.quantidade" />
                </mat-form-field>
                <mat-form-field appearance="outline">
                  <mat-label>Centro de Custo</mat-label>
                  <input matInput [(ngModel)]="req.centroCusto" />
                </mat-form-field>
              </div>
              <button mat-flat-button (click)="lancarRequisicao()">Baixar Estoque e Contabilizar Consumo</button>
            </mat-card>
          </div>

          <div class="table-wrap">
            <table class="gov-table">
              <thead>
                <tr>
                  <th>Código</th>
                  <th>Material / Localização</th>
                  <th>Qtd. Atual</th>
                  <th>Mínimo</th>
                  <th>Custo Médio</th>
                  <th>Valor Total</th>
                  <th>Situação</th>
                </tr>
              </thead>
              <tbody>
                @for (m of materiais(); track m.id) {
                  <tr>
                    <td><code>{{ m.codigo }}</code></td>
                    <td>
                      <strong>{{ m.descricao }}</strong>
                      <div class="muted">{{ m.almoxarifado }} • {{ m.localizacaoFisica }}</div>
                    </td>
                    <td><strong>{{ m.quantidadeAtual }} {{ m.unidade }}</strong></td>
                    <td>{{ m.estoqueMinimo }}</td>
                    <td>{{ m.custoMedioPonderado | currency: 'BRL' }}</td>
                    <td><strong>{{ m.valorTotalEstoque | currency: 'BRL' }}</strong></td>
                    <td>
                      @if (m.abaixoDoMinimo) {
                        <span class="badge warn">Reposição</span>
                      } @else {
                        <span class="badge ok">Normal</span>
                      }
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>
      </mat-tab>

      <mat-tab label="Relatório Curva ABC">
        <div class="tab-body">
          <div class="table-wrap">
            <table class="gov-table">
              <thead>
                <tr>
                  <th>Classe</th>
                  <th>Código</th>
                  <th>Material</th>
                  <th>Qtd.</th>
                  <th>Valor em Estoque</th>
                  <th>% Valor</th>
                  <th>% Acumulado</th>
                </tr>
              </thead>
              <tbody>
                @for (item of curvaAbc(); track item.materialId) {
                  <tr>
                    <td>
                      <span class="badge" [class.primary]="item.classeAbc === 'A'" [class.warn]="item.classeAbc === 'B'">
                        Classe {{ item.classeAbc }}
                      </span>
                    </td>
                    <td><code>{{ item.codigo }}</code></td>
                    <td><strong>{{ item.descricao }}</strong></td>
                    <td>{{ item.quantidadeAtual }}</td>
                    <td><strong>{{ item.valorTotal | currency: 'BRL' }}</strong></td>
                    <td>{{ item.percentualValor }}%</td>
                    <td>{{ item.percentualAcumulado }}%</td>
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
    .tab-body { padding-top: 18px; display: flex; flex-direction: column; gap: 16px; }
    .inv-row { display: flex; align-items: center; justify-content: space-between; gap: 10px; margin-top: 10px; flex-wrap: wrap; }
    .two-col { display: grid; grid-template-columns: repeat(auto-fit, minmax(340px, 1fr)); gap: 16px; }
    .form-card { padding: 18px !important; border-radius: 14px !important; border: 1px solid var(--mat-sys-outline-variant); h3 { margin: 0 0 12px; font-size: 1rem; } }
    .full { width: 100%; }
    .row-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; }
    .muted { color: var(--mat-sys-on-surface-variant); font-size: 0.8rem; }
    .feedback-banner { display: flex; align-items: center; justify-content: space-between; padding: 8px 14px; border-radius: 10px; margin-bottom: 14px; background: #dcfce7; color: #166534; font-size: 0.88rem; &.error { background: #fee2e2; color: #991b1b; } }
  `,
})
export class AlmoxarifadoComponent implements OnInit {
  private readonly api = inject(AlmoxarifadoPatrimonioApiService);
  readonly locais = signal<AlmoxarifadoLocalDto[]>([]);
  readonly materiais = signal<MaterialDto[]>([]);
  readonly curvaAbc = signal<CurvaAbcDto[]>([]);
  readonly feedback = signal<string | null>(null);
  readonly feedbackErro = signal(false);

  private readonly hoje = new Date().toISOString().slice(0, 10);

  entrada = { materialId: '', tipo: 1, dataMovimento: this.hoje, quantidade: 50, valorUnitario: 28.0, documentoReferencia: 'NF-2026-991' };
  req = { materialId: '', dataMovimento: this.hoje, quantidade: 10, centroCusto: 'Secretaria de Administração e Finanças' };

  ngOnInit(): void {
    this.recarregar();
  }

  recarregar(): void {
    this.api.getLocais().subscribe((d) => this.locais.set(d));
    this.api.getMateriais().subscribe((d) => {
      this.materiais.set(d);
      if (d.length > 0) {
        if (!this.entrada.materialId) this.entrada.materialId = d[0].id;
        if (!this.req.materialId) this.req.materialId = d[0].id;
      }
    });
    this.api.getCurvaAbc().subscribe((d) => this.curvaAbc.set(d));
  }

  private avisar(msg: string, erro = false): void {
    this.feedback.set(msg);
    this.feedbackErro.set(erro);
  }

  toggleInventario(l: AlmoxarifadoLocalDto): void {
    this.api.toggleInventario(l.id).subscribe({
      next: (res) => { this.avisar(res.message); this.recarregar(); },
      error: (err) => this.avisar(err?.error?.error ?? 'Erro ao alternar inventário.', true),
    });
  }

  lancarEntrada(): void {
    this.api.registrarEntrada(this.entrada).subscribe({
      next: (res) => { this.avisar(`${res.message} (SIAFIC #${res.numeroControleContabil})`); this.recarregar(); },
      error: (err) => this.avisar(err?.error?.error ?? 'Erro na entrada.', true),
    });
  }

  lancarRequisicao(): void {
    this.api.registrarRequisicao(this.req).subscribe({
      next: (res) => { this.avisar(`${res.message} (SIAFIC #${res.numeroControleContabil})`); this.recarregar(); },
      error: (err) => this.avisar(err?.error?.error ?? 'Erro na requisição.', true),
    });
  }
}
