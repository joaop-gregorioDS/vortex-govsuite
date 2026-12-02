import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { DEMO_ACCOUNTS, DemoAccount } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
  ],
  template: `
    <div class="login-page">
      <div class="login-shell">
        <div class="login-hero">
          <div class="hero-brand">
            <div class="hero-mark">V</div>
            <div>
              <div class="hero-title">Vortex GovSuite</div>
              <div class="hero-sub">Sistema Integrado de Gestão Pública</div>
            </div>
          </div>

          <h1>Gestão pública integrada com aderência ao SIAFIC</h1>
          <p>
            Protótipo desenvolvido pela <strong>Vortex Tecnologia</strong> baseado no Pregão Eletrônico
            nº 057/2026-PE (Prefeitura Municipal de Pacajus/CE), cobrindo Contabilidade, Licitações,
            Almoxarifado, Patrimônio e Portal da Transparência.
          </p>

          <div class="hero-pills">
            <span>Decreto 10.540/2020 (SIAFIC)</span>
            <span>Lei 14.133/2021</span>
            <span>Lei 12.527/2011 &amp; LC 131/2009</span>
          </div>

          <a mat-stroked-button routerLink="/transparencia" class="public-portal-btn">
            <mat-icon>public</mat-icon>
            Acessar Portal da Transparência (Acesso Livre)
          </a>
        </div>

        <mat-card class="login-card">
          <h2>Acesso por CPF</h2>
          <p class="card-sub">
            Conforme SIAFIC art. 11 §1º, o acesso é individual e vinculado ao CPF do servidor.
          </p>

          <form (ngSubmit)="submit()" class="login-form">
            <mat-form-field appearance="outline">
              <mat-label>CPF</mat-label>
              <input
                matInput
                name="cpf"
                [(ngModel)]="cpf"
                placeholder="000.000.000-00"
                required
                autocomplete="username"
              />
              <mat-icon matPrefix>badge</mat-icon>
            </mat-form-field>

            <mat-form-field appearance="outline">
              <mat-label>Senha</mat-label>
              <input
                matInput
                name="password"
                [(ngModel)]="password"
                type="password"
                required
                autocomplete="current-password"
              />
              <mat-icon matPrefix>lock</mat-icon>
            </mat-form-field>

            @if (error()) {
              <div class="error-box">{{ error() }}</div>
            }

            <button mat-flat-button type="submit" [disabled]="loading()" class="submit-btn">
              {{ loading() ? 'Autenticando...' : 'Entrar no Sistema' }}
            </button>
          </form>

          <div class="demo-section">
            <div class="demo-title">Perfis de demonstração (senha: <code>Vortex&#64;2026</code>)</div>
            <div class="demo-grid">
              @for (acc of demoAccounts; track acc.cpf) {
                <button type="button" class="demo-chip" (click)="fillDemo(acc)">
                  <strong>{{ acc.label }}</strong>
                  <span>{{ acc.cpf }}</span>
                </button>
              }
            </div>
          </div>
        </mat-card>
      </div>
    </div>
  `,
  styles: `
    .login-page {
      min-height: 100vh;
      display: grid;
      place-items: center;
      padding: 24px;
      background:
        radial-gradient(circle at 12% 18%, rgba(0, 92, 187, 0.14), transparent 40%),
        radial-gradient(circle at 88% 82%, rgba(0, 165, 207, 0.14), transparent 42%),
        var(--mat-sys-surface);
    }

    .login-shell {
      width: 100%;
      max-width: 1040px;
      display: grid;
      grid-template-columns: 1.1fr 0.9fr;
      gap: 36px;
      align-items: center;
    }

    @media (max-width: 860px) {
      .login-shell {
        grid-template-columns: 1fr;
      }
    }

    .hero-brand {
      display: flex;
      align-items: center;
      gap: 14px;
      margin-bottom: 24px;
    }

    .hero-mark {
      width: 48px;
      height: 48px;
      border-radius: 14px;
      background: linear-gradient(135deg, #005cbb 0%, #00a5cf 100%);
      color: #fff;
      font-weight: 800;
      font-size: 1.5rem;
      display: grid;
      place-items: center;
    }

    .hero-title {
      font-size: 1.3rem;
      font-weight: 800;
      letter-spacing: -0.02em;
    }

    .hero-sub {
      font-size: 0.85rem;
      color: var(--mat-sys-on-surface-variant);
    }

    .login-hero h1 {
      font-size: 2rem;
      line-height: 1.2;
      margin: 0 0 14px;
      letter-spacing: -0.03em;
    }

    .login-hero p {
      color: var(--mat-sys-on-surface-variant);
      line-height: 1.6;
      margin: 0 0 20px;
    }

    .hero-pills {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
      margin-bottom: 24px;

      span {
        font-size: 0.76rem;
        font-weight: 600;
        padding: 5px 11px;
        border-radius: 999px;
        border: 1px solid var(--mat-sys-outline-variant);
        background: var(--mat-sys-surface-container-low);
      }
    }

    .public-portal-btn {
      border-radius: 10px !important;
    }

    .login-card {
      padding: 28px !important;
      border-radius: 18px !important;
      border: 1px solid var(--mat-sys-outline-variant);

      h2 {
        margin: 0 0 6px;
        font-size: 1.35rem;
        font-weight: 700;
      }

      .card-sub {
        margin: 0 0 20px;
        font-size: 0.84rem;
        color: var(--mat-sys-on-surface-variant);
      }
    }

    .login-form {
      display: flex;
      flex-direction: column;
      gap: 10px;
    }

    .submit-btn {
      height: 46px;
      border-radius: 10px !important;
      font-weight: 600;
    }

    .error-box {
      padding: 10px 12px;
      border-radius: 8px;
      background: #fee2e2;
      color: #991b1b;
      font-size: 0.84rem;
    }

    .demo-section {
      margin-top: 22px;
      padding-top: 16px;
      border-top: 1px solid var(--mat-sys-outline-variant);
    }

    .demo-title {
      font-size: 0.78rem;
      color: var(--mat-sys-on-surface-variant);
      margin-bottom: 10px;
    }

    .demo-grid {
      display: grid;
      grid-template-columns: repeat(2, 1fr);
      gap: 8px;
    }

    .demo-chip {
      text-align: left;
      padding: 8px 10px;
      border-radius: 10px;
      border: 1px solid var(--mat-sys-outline-variant);
      background: var(--mat-sys-surface-container-low);
      color: inherit;
      cursor: pointer;
      display: flex;
      flex-direction: column;
      gap: 2px;
      font-size: 0.76rem;
      transition: border-color 0.15s ease;

      &:hover {
        border-color: var(--mat-sys-primary);
      }

      span {
        color: var(--mat-sys-on-surface-variant);
        font-family: monospace;
      }
    }
  `,
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly demoAccounts = DEMO_ACCOUNTS;
  cpf = '529.982.247-25';
  password = '';
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  fillDemo(acc: DemoAccount): void {
    this.cpf = acc.cpf;
    this.password = 'Vortex@2026';
    this.error.set(null);
  }

  submit(): void {
    this.error.set(null);
    this.loading.set(true);
    this.auth.login(this.cpf, this.password).subscribe({
      next: () => {
        this.loading.set(false);
        this.router.navigate(['/dashboard']);
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(err?.error?.error ?? 'CPF ou senha inválidos.');
      },
    });
  }
}
