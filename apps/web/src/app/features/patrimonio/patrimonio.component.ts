import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import {
  AlmoxarifadoPatrimonioApiService,
  BemPatrimonialDto,
} from '../../core/api/almoxarifado-patrimonio-api.service';

@Component({
  selector: 'app-patrimonio',
  standalone: true,
  imports: [CurrencyPipe, MatCardModule, MatButtonModule, MatIconModule],
  template: `
    <div class="page-header">
      <div>
        <h1>Patrimônio Público</h1>
        <p class="subtitle">
          Tombamento, controle de responsável/localização, depreciação mensal automática (TR 4.8.29) e contabilização integrada (TR 4.8.45).
        </p>
      </div>
      <div class="btn-row">
        <button mat-flat-button (click)="executarDepreciacao()">
          <mat-icon>calculate</mat-icon>
          Executar Depreciação Mensal
        </button>
        <button mat-stroked-button (click)="recarregar()">
          <mat-icon>refresh</mat-icon>
          Atualizar
        </button>
      </div>
    </div>

    @if (feedback()) {
      <div class="feedback-banner" [class.error]="feedbackErro()">
        <span>{{ feedback() }}</span>
        <button mat-icon-button (click)="feedback.set(null)"><mat-icon>close</mat-icon></button>
      </div>
    }

    <div class="table-wrap">
      <table class="gov-table">
        <thead>
          <tr>
            <th>Tombamento</th>
            <th>Descrição / Grupo</th>
            <th>Localização / Responsável</th>
            <th>Aquisição</th>
            <th>Depreciação Acum.</th>
            <th>Valor Líquido</th>
            <th>Status</th>
            <th>Ações</th>
          </tr>
        </thead>
        <tbody>
          @for (b of bens(); track b.id) {
            <tr>
              <td><code>{{ b.numeroTombamento }}</code></td>
              <td>
                <strong>{{ b.descricao }}</strong>
                <div class="muted">{{ b.tipo }} • {{ b.grupoClasse }}</div>
              </td>
              <td>
                <div>{{ b.setorLocalizacao }}</div>
                <div class="muted">Resp: {{ b.responsavelNome }}</div>
              </td>
              <td>{{ b.valorAquisicao | currency: 'BRL' }}</td>
              <td>{{ b.depreciacaoAcumulada | currency: 'BRL' }}</td>
              <td><strong>{{ b.valorLiquidoContabil | currency: 'BRL' }}</strong></td>
              <td>
                <span class="badge" [class.ok]="b.status === 'EmUso'" [class.warn]="b.status === 'Baixado'">
                  {{ b.status }}
                </span>
              </td>
              <td>
                <button mat-stroked-button (click)="baixarTermo(b)">Termo</button>
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: `
    .btn-row { display: flex; gap: 10px; flex-wrap: wrap; }
    .muted { color: var(--mat-sys-on-surface-variant); font-size: 0.8rem; }
    .feedback-banner { display: flex; align-items: center; justify-content: space-between; padding: 8px 14px; border-radius: 10px; margin-bottom: 14px; background: #dcfce7; color: #166534; font-size: 0.88rem; &.error { background: #fee2e2; color: #991b1b; } }
  `,
})
export class PatrimonioComponent implements OnInit {
  private readonly api = inject(AlmoxarifadoPatrimonioApiService);
  readonly bens = signal<BemPatrimonialDto[]>([]);
  readonly feedback = signal<string | null>(null);
  readonly feedbackErro = signal(false);

  private readonly hoje = new Date().toISOString().slice(0, 10);

  ngOnInit(): void {
    this.recarregar();
  }

  recarregar(): void {
    this.api.getBens().subscribe((d) => this.bens.set(d));
  }

  private avisar(msg: string, erro = false): void {
    this.feedback.set(msg);
    this.feedbackErro.set(erro);
  }

  executarDepreciacao(): void {
    this.api.executarDepreciacao(this.hoje).subscribe({
      next: (res) => { this.avisar(res.message); this.recarregar(); },
      error: (err) => this.avisar(err?.error?.error ?? 'Erro ao executar depreciação.', true),
    });
  }

  baixarTermo(b: BemPatrimonialDto): void {
    this.api.getTermoResponsabilidade(b.id).subscribe({
      next: (termo) => {
        const blob = new Blob([JSON.stringify(termo, null, 2)], { type: 'application/json' });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `termo-responsabilidade-${b.numeroTombamento}.json`;
        a.click();
        URL.revokeObjectURL(url);
        this.avisar(`Termo de Guarda e Responsabilidade de ${b.numeroTombamento} gerado!`);
      },
    });
  }
}
