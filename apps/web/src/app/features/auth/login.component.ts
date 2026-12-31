import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { DEMO_ACCOUNTS, MfaChallenge } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';

const DEMO_PASSWORD = 'Vortex@2026';

@Component({
  selector: 'app-login',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="wrap">
      <section class="hero">
        <div class="brand"><div class="logo">V</div><div><b>Vortex GovSuite</b><span>Demonstração · Vortex Software</span></div></div>
        <h1>A gestão municipal integrada em um só lugar.</h1>
        <p>Sistema de gestão pública que liga contabilidade, licitações, almoxarifado, patrimônio e portal da transparência em um único fluxo.</p>
        <ul>
          <li>Contabilidade com partidas dobradas e correção só por estorno</li>
          <li>Licitações pela Lei 14.133, com empate ficto ME/EPP</li>
          <li>Contrato que gera empenho automaticamente</li>
          <li>Transparência pública com CPF mascarado e dados abertos</li>
        </ul>
        <p class="stack">Angular 22 · C# / .NET 10 · PostgreSQL</p>
        <a class="portal" routerLink="/transparencia">Acessar o Portal da Transparência (sem login)</a>
      </section>

      <section class="box">
        <h2>Entrar</h2>
        @if (error()) { <div class="error" role="alert">{{ error() }}</div> }
        @if (!challenge()) {
          <form (ngSubmit)="submit()">
            <label><span>Perfil de demonstração</span>
              <select name="perfil" (change)="pick($any($event.target).value)">
                <option value="">Selecione um perfil…</option>
                @for (acc of accounts; track acc.cpf) { <option [value]="acc.cpf">{{ acc.label }}</option> }
              </select>
            </label>
            <label><span>CPF</span><input name="cpf" [(ngModel)]="cpf" placeholder="000.000.000-00" autocomplete="username" required /></label>
            <label><span>Senha</span><input name="password" type="password" [(ngModel)]="password" autocomplete="current-password" required /></label>
            <button class="primary" [disabled]="loading() || !cpf || !password">{{ loading() ? 'Conferindo…' : 'Continuar' }}</button>
          </form>
        } @else {
          <form (ngSubmit)="confirm()">
            <p class="muted">Autenticação em dois fatores: informe o código de 6 dígitos.</p>
            <label><span>Código de verificação</span><input class="code" name="code" [(ngModel)]="code" inputmode="numeric" maxlength="6" autocomplete="one-time-code" /></label>
            <div class="hint">
              <span>Modo demonstração — código atual: <b data-testid="codigo-demo">{{ challenge()!.demoCode }}</b></span>
              <button type="button" class="soft" (click)="code = challenge()!.demoCode">Preencher</button>
            </div>
            <button class="primary" [disabled]="loading() || code.length !== 6">{{ loading() ? 'Entrando…' : 'Entrar' }}</button>
            <button type="button" class="soft" (click)="back()">Voltar</button>
          </form>
        }
        <p class="muted note">Ambiente de demonstração com dados fictícios. Senha dos perfis: <b>Vortex&#64;2026</b>.</p>
      </section>
    </div>
  `,
  styles: `
    :host { display: grid; place-items: center; min-height: 100vh; padding: 24px; }
    .wrap { display: grid; grid-template-columns: 1.1fr 1fr; gap: 32px; width: min(1100px, 100%); align-items: center; }
    .hero { border-radius: 40px; padding: clamp(24px, 4vw, 46px); color: #fff; background: var(--vortex-gradient); box-shadow: 0 24px 60px rgba(204, 0, 51, .28); }
    .hero h1 { font-size: clamp(1.7rem, 3vw, 2.4rem); line-height: 1.18; margin: 28px 0 14px; }
    .hero p, .hero li { line-height: 1.6; opacity: .94; }
    .hero ul { padding-left: 20px; }
    .hero .stack { font-size: .85rem; opacity: .85; }
    .portal { color: #fff; font-weight: 700; }
    .brand { display: flex; gap: 14px; align-items: center; }
    .brand span { display: block; font-size: .78rem; text-transform: uppercase; letter-spacing: .04em; opacity: .8; }
    .logo { width: 52px; height: 52px; border-radius: 16px; background: rgba(255, 255, 255, .22); display: grid; place-items: center; font-size: 1.4rem; font-weight: 800; }
    .box { padding: 30px; border-radius: 24px; background: var(--mat-sys-surface-container-lowest); box-shadow: 0 10px 30px rgba(15, 23, 42, .1); }
    .box h2 { margin: 0; font-size: 1.5rem; }
    form { display: flex; flex-direction: column; gap: 14px; margin-top: 18px; }
    label { display: flex; flex-direction: column; gap: 4px; font-size: .78rem; font-weight: 600; color: var(--mat-sys-on-surface-variant); }
    input, select { font: inherit; font-size: .9rem; padding: 10px 12px; border-radius: 12px; border: 1px solid var(--mat-sys-outline-variant); background: var(--mat-sys-surface-container-low); color: var(--mat-sys-on-surface); }
    input:focus, select:focus { outline: 2px solid #cc0033; outline-offset: 1px; }
    .code { font-size: 1.3rem; letter-spacing: .35em; text-align: center; }
    button { border: 0; border-radius: 999px; padding: 11px 18px; font: inherit; font-weight: 700; cursor: pointer; }
    .primary { color: #fff; background: var(--vortex-gradient); }
    .primary:disabled { opacity: .5; cursor: not-allowed; }
    .soft { background: #fff0f3; color: #9f1239; }
    .hint { display: flex; flex-wrap: wrap; gap: 10px; align-items: center; justify-content: space-between; padding: 12px 16px; border-radius: 14px; background: #e0f2fe; color: #075985; font-size: .85rem; }
    .hint b { font-family: ui-monospace, Consolas, monospace; font-size: 1.1rem; letter-spacing: .15em; }
    .error { margin-top: 14px; padding: 10px 12px; border-radius: 12px; background: #fee2e2; color: #991b1b; font-size: .84rem; }
    .muted { color: var(--mat-sys-on-surface-variant); font-size: .82rem; margin: 0; }
    .note { margin-top: 16px; }
    @media (max-width: 860px) { .wrap { grid-template-columns: 1fr; max-width: 520px; } }
  `,
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly accounts = DEMO_ACCOUNTS;
  cpf = '';
  password = '';
  code = '';
  readonly challenge = signal<MfaChallenge | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  pick(cpf: string): void {
    this.error.set(null);
    if (!cpf) return;
    this.cpf = cpf;
    this.password = DEMO_PASSWORD;
  }

  back(): void {
    this.challenge.set(null);
    this.code = '';
    this.error.set(null);
  }

  submit(): void {
    this.error.set(null);
    this.loading.set(true);
    this.auth.login(this.cpf, this.password).subscribe({
      next: (challenge) => {
        this.loading.set(false);
        this.challenge.set(challenge);
      },
      error: (err) => this.fail(err, 'CPF ou senha inválidos.'),
    });
  }

  confirm(): void {
    this.error.set(null);
    this.loading.set(true);
    this.auth.verify(this.challenge()!.mfaToken, this.code).subscribe({
      next: () => {
        this.loading.set(false);
        this.router.navigate(['/dashboard']);
      },
      error: (err) => this.fail(err, 'Não foi possível confirmar o código.'),
    });
  }

  private fail(err: { error?: { error?: string } }, fallback: string): void {
    this.loading.set(false);
    this.error.set(err?.error?.error ?? fallback);
  }
}
