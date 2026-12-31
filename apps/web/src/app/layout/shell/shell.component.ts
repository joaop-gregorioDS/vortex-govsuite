import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { ThemeService } from '../../core/theme/theme.service';

interface NavItem {
  label: string;
  icon: string;
  route: string;
  badge?: string;
}

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    MatSidenavModule,
    MatToolbarModule,
    MatListModule,
    MatIconModule,
    MatButtonModule,
    MatDividerModule,
    MatTooltipModule,
  ],
  template: `
    <mat-sidenav-container class="shell-container">
      <mat-sidenav [opened]="sidenavOpen()" mode="side" class="shell-sidenav">
        <div class="brand">
          <div class="brand-mark">V</div>
          <div>
            <div class="brand-name">Vortex GovSuite</div>
            <div class="brand-sub">Município Exemplo/CE • Exercício 2026</div>
          </div>
        </div>

        <mat-nav-list class="nav-list">
          <div class="nav-section">Principal</div>
          @for (item of principalNav; track item.route) {
            <a mat-list-item [routerLink]="item.route" routerLinkActive="active-link">
              <mat-icon matListItemIcon>{{ item.icon }}</mat-icon>
              <span matListItemTitle>{{ item.label }}</span>
            </a>
          }

          <mat-divider class="nav-divider" />
          <div class="nav-section">Módulos do Lote Único</div>
          @for (item of modulosNav; track item.route) {
            <a mat-list-item [routerLink]="item.route" routerLinkActive="active-link">
              <mat-icon matListItemIcon>{{ item.icon }}</mat-icon>
              <span matListItemTitle>{{ item.label }}</span>
              @if (item.badge) {
                <span matListItemMeta class="mini-badge">{{ item.badge }}</span>
              }
            </a>
          }

          <mat-divider class="nav-divider" />
          <div class="nav-section">Governança</div>
          <a mat-list-item routerLink="/prestacao-contas" routerLinkActive="active-link">
            <mat-icon matListItemIcon>assessment</mat-icon>
            <span matListItemTitle>Prestação de Contas</span>
          </a>
          <a mat-list-item routerLink="/auditoria" routerLinkActive="active-link">
            <mat-icon matListItemIcon>verified_user</mat-icon>
            <span matListItemTitle>Auditoria SIAFIC</span>
          </a>
          <a mat-list-item routerLink="/transparencia" target="_blank">
            <mat-icon matListItemIcon>public</mat-icon>
            <span matListItemTitle>Portal da Transparência</span>
            <mat-icon matListItemMeta class="ext-icon">open_in_new</mat-icon>
          </a>
        </mat-nav-list>

        <div class="sidenav-footer">
          <div class="user-card">
            <div class="user-name">{{ auth.user()?.nomeCompleto }}</div>
            <div class="user-meta">CPF: {{ formatCpf(auth.user()?.cpf) }}</div>
            <div class="user-roles">
              @for (role of auth.user()?.roles ?? []; track role) {
                <span class="badge primary">{{ role }}</span>
              }
            </div>
          </div>
        </div>
      </mat-sidenav>

      <mat-sidenav-content class="shell-content">
        <mat-toolbar class="shell-toolbar">
          <button mat-icon-button (click)="sidenavOpen.set(!sidenavOpen())" aria-label="Alternar menu">
            <mat-icon>menu</mat-icon>
          </button>

          <span class="toolbar-title">Prefeitura do Município Exemplo/CE</span>
          <span class="badge warn demo-pill">Demonstração somente leitura • Dados fictícios</span>

          <span class="spacer"></span>

          <button
            mat-icon-button
            (click)="theme.toggle()"
            [matTooltip]="theme.isDark() ? 'Alternar para modo claro' : 'Alternar para modo escuro'"
          >
            <mat-icon>{{ theme.isDark() ? 'light_mode' : 'dark_mode' }}</mat-icon>
          </button>

          <button mat-stroked-button (click)="auth.logout()" class="logout-btn">
            <mat-icon>logout</mat-icon>
            Sair
          </button>
        </mat-toolbar>

        <main class="main-body">
          <router-outlet />
        </main>
      </mat-sidenav-content>
    </mat-sidenav-container>
  `,
  styles: `
    .shell-container {
      height: 100vh;
    }

    .shell-sidenav {
      width: 276px;
      border-right: 1px solid var(--mat-sys-outline-variant);
      background: var(--mat-sys-surface-container-lowest);
      display: flex;
      flex-direction: column;
    }

    .brand {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 18px 16px;
      border-bottom: 1px solid var(--mat-sys-outline-variant);
    }

    .brand-mark {
      width: 38px;
      height: 38px;
      border-radius: 10px;
      background: var(--vortex-gradient);
      color: #fff;
      font-weight: 800;
      font-size: 1.2rem;
      display: grid;
      place-items: center;
      flex-shrink: 0;
    }

    .brand-name {
      font-weight: 700;
      font-size: 1rem;
      letter-spacing: -0.02em;
    }

    .brand-sub {
      font-size: 0.74rem;
      color: var(--mat-sys-on-surface-variant);
    }

    .nav-list {
      padding: 8px;
      flex: 1;
    }

    .nav-section {
      font-size: 0.7rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.06em;
      color: var(--mat-sys-on-surface-variant);
      padding: 10px 14px 4px;
    }

    .nav-divider {
      margin: 8px 0;
    }

    .active-link {
      background: var(--mat-sys-primary-container) !important;
      color: var(--mat-sys-on-primary-container) !important;
      border-radius: 10px;
      font-weight: 600;
    }

    .mini-badge {
      font-size: 0.68rem;
      padding: 2px 7px;
      border-radius: 999px;
      background: var(--mat-sys-surface-container-high);
      color: var(--mat-sys-on-surface-variant);
    }

    .ext-icon {
      font-size: 16px;
      width: 16px;
      height: 16px;
    }

    .sidenav-footer {
      padding: 12px;
      border-top: 1px solid var(--mat-sys-outline-variant);
    }

    .user-card {
      padding: 10px 12px;
      border-radius: 10px;
      background: var(--mat-sys-surface-container-low);
    }

    .user-name {
      font-size: 0.85rem;
      font-weight: 600;
    }

    .user-meta {
      font-size: 0.74rem;
      color: var(--mat-sys-on-surface-variant);
      margin-top: 2px;
    }

    .user-roles {
      display: flex;
      flex-wrap: wrap;
      gap: 4px;
      margin-top: 8px;
    }

    .shell-toolbar {
      border-bottom: 1px solid var(--mat-sys-outline-variant);
      background: var(--mat-sys-surface);
      gap: 10px;
      position: sticky;
      top: 0;
      z-index: 10;
    }

    .toolbar-title {
      font-weight: 600;
      font-size: 0.95rem;
    }

    .demo-pill {
      margin-left: 6px;
    }

    .spacer {
      flex: 1;
    }

    .logout-btn {
      margin-left: 4px;
    }

    .main-body {
      padding: 24px 28px;
      max-width: 1400px;
      margin: 0 auto;
    }
  `,
})
export class ShellComponent {
  readonly auth = inject(AuthService);
  readonly theme = inject(ThemeService);
  readonly sidenavOpen = signal(true);

  readonly principalNav: NavItem[] = [
    { label: 'Painel Geral', icon: 'dashboard', route: '/dashboard' },
    { label: 'Cadastros Comuns', icon: 'folder_shared', route: '/cadastros' },
  ];

  readonly modulosNav: NavItem[] = [
    { label: 'Contabilidade & Orçamento', icon: 'account_balance', route: '/contabilidade' },
    { label: 'Licitações & Contratos', icon: 'gavel', route: '/licitacoes' },
    { label: 'Almoxarifado', icon: 'inventory_2', route: '/almoxarifado' },
    { label: 'Patrimônio', icon: 'domain', route: '/patrimonio' },
  ];

  formatCpf(cpf?: string): string {
    if (!cpf || cpf.length !== 11) return cpf ?? '';
    return `${cpf.slice(0, 3)}.${cpf.slice(3, 6)}.${cpf.slice(6, 9)}-${cpf.slice(9)}`;
  }
}
