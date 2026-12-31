import { Component, OnInit, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { DashboardResumo, GovApiService } from '../../core/api/gov-api.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [RouterLink, MatCardModule, MatIconModule, MatButtonModule],
  template: `
    <div class="page-header">
      <div>
        <h1>Painel de Gestão Municipal</h1>
        <p class="subtitle">
          {{ resumo()?.entidade ?? 'Prefeitura do Município Exemplo/CE' }} • Exercício
          {{ resumo()?.exercicio ?? 2026 }}
        </p>
      </div>
      <a mat-flat-button routerLink="/cadastros">
        <mat-icon>folder_shared</mat-icon>
        Gerenciar Cadastros Comuns
      </a>
    </div>

    @if (resumo(); as r) {
      <div class="kpi-grid">
        <mat-card class="kpi-card">
          <div class="kpi-label">Órgãos / Unidades</div>
          <div class="kpi-value">{{ r.contadores.orgaos }} / {{ r.contadores.unidadesOrcamentarias }}</div>
        </mat-card>
        <mat-card class="kpi-card">
          <div class="kpi-label">Credores / Fornecedores</div>
          <div class="kpi-value">{{ r.contadores.credores }}</div>
        </mat-card>
        <mat-card class="kpi-card">
          <div class="kpi-label">Contas PCASP</div>
          <div class="kpi-value">{{ r.contadores.contasPcasp }}</div>
        </mat-card>
        <mat-card class="kpi-card">
          <div class="kpi-label">Usuários SIAFIC Ativos</div>
          <div class="kpi-value">{{ r.contadores.usuariosAtivos }}</div>
        </mat-card>
        <mat-card class="kpi-card">
          <div class="kpi-label">Eventos de Auditoria</div>
          <div class="kpi-value">{{ r.contadores.eventosAuditoria }}</div>
        </mat-card>
      </div>
    }

    <mat-card class="modules-card">
      <h2>Ecossistema Integrado — Lote Único (PE 012/2026)</h2>
      <p class="subtitle">
        Fluxo contínuo sem redigitação: Licitação → Contrato → Empenho → Almoxarifado/Patrimônio →
        Liquidação → Pagamento → Portal da Transparência.
      </p>

      <div class="modules-grid">
        @for (m of modulos; track m.titulo) {
          <a [routerLink]="m.rota" class="module-tile">
            <div class="tile-top">
              <mat-icon>{{ m.icone }}</mat-icon>
              <span class="badge" [class.ok]="m.pronto" [class.primary]="!m.pronto">{{ m.status }}</span>
            </div>
            <h3>{{ m.titulo }}</h3>
            <p>{{ m.descricao }}</p>
          </a>
        }
      </div>
    </mat-card>

    @if (resumo(); as r) {
      <footer class="siafic-footer">{{ r.rodapeSiafic }} • Identificação SIAFIC art. 9º, III</footer>
    }
  `,
  styles: `
    .modules-card {
      padding: 22px !important;
      border-radius: 16px !important;
      border: 1px solid var(--mat-sys-outline-variant);

      h2 {
        margin: 0 0 4px;
        font-size: 1.15rem;
      }

      .subtitle {
        margin: 0 0 18px;
        font-size: 0.875rem;
        color: var(--mat-sys-on-surface-variant);
      }
    }

    .modules-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));
      gap: 14px;
    }

    .module-tile {
      display: block;
      text-decoration: none;
      color: inherit;
      padding: 16px;
      border-radius: 12px;
      border: 1px solid var(--mat-sys-outline-variant);
      background: var(--mat-sys-surface-container-low);
      transition: transform 0.15s ease, border-color 0.15s ease;

      &:hover {
        transform: translateY(-2px);
        border-color: var(--mat-sys-primary);
      }

      h3 {
        margin: 12px 0 6px;
        font-size: 0.98rem;
      }

      p {
        margin: 0;
        font-size: 0.82rem;
        line-height: 1.5;
        color: var(--mat-sys-on-surface-variant);
      }
    }

    .tile-top {
      display: flex;
      justify-content: space-between;
      align-items: center;

      mat-icon {
        color: var(--mat-sys-primary);
      }
    }

    .siafic-footer {
      margin-top: 24px;
      font-size: 0.78rem;
      color: var(--mat-sys-on-surface-variant);
      text-align: right;
    }
  `,
})
export class DashboardComponent implements OnInit {
  private readonly api = inject(GovApiService);
  readonly resumo = signal<DashboardResumo | null>(null);

  readonly modulos = [
    {
      titulo: '1. Contabilidade & Orçamento',
      icone: 'account_balance',
      rota: '/contabilidade',
      status: 'Ativo (Fase 1)',
      pronto: true,
      descricao: 'LOA, créditos adicionais, empenho, liquidação, pagamento, partidas dobradas SIAFIC e OFX.',
    },
    {
      titulo: '2. Licitações & Contratos',
      icone: 'gavel',
      rota: '/licitacoes',
      status: 'Ativo (Fase 2)',
      pronto: true,
      descricao: 'Lei 14.133, pesquisa de preços, ME/EPP, Atas de RP, controle de saldos e exportação PNCP.',
    },
    {
      titulo: '3. Almoxarifado',
      icone: 'inventory_2',
      rota: '/almoxarifado',
      status: 'Ativo (Fase 3)',
      pronto: true,
      descricao: 'Entradas por ordem de fornecimento, requisições, custo médio ponderado, inventário e Curva ABC.',
    },
    {
      titulo: '4. Patrimônio',
      icone: 'domain',
      rota: '/patrimonio',
      status: 'Ativo (Fase 3)',
      pronto: true,
      descricao: 'Tombamento, termos de responsabilidade, depreciação mensal automática e impairment.',
    },
    {
      titulo: '5. Portal da Transparência',
      icone: 'public',
      rota: '/transparencia',
      status: 'Ativo (Fase 4)',
      pronto: true,
      descricao: 'Acesso público sem login (Lei 12.527/2011 e LC 131/2009), dados abertos CSV/JSON e proteção LGPD.',
    },
  ];

  ngOnInit(): void {
    this.api.getDashboardResumo().subscribe({
      next: (data) => this.resumo.set(data),
    });
  }
}
