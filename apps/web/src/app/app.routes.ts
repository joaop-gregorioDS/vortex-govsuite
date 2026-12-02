import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { LoginComponent } from './features/auth/login.component';
import { TransparenciaPublicaComponent } from './features/transparencia/transparencia-publica.component';
import { ShellComponent } from './layout/shell/shell.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'transparencia', component: TransparenciaPublicaComponent },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
      },
      {
        path: 'cadastros',
        loadComponent: () =>
          import('./features/cadastros/cadastros.component').then((m) => m.CadastrosComponent),
      },
      {
        path: 'auditoria',
        loadComponent: () =>
          import('./features/auditoria/auditoria.component').then((m) => m.AuditoriaComponent),
      },
      {
        path: 'prestacao-contas',
        loadComponent: () =>
          import('./features/prestacao-contas/prestacao-contas.component').then(
            (m) => m.PrestacaoContasComponent,
          ),
      },
      {
        path: 'contabilidade',
        loadComponent: () =>
          import('./features/contabilidade/contabilidade.component').then(
            (m) => m.ContabilidadeComponent,
          ),
      },
      {
        path: 'licitacoes',
        loadComponent: () =>
          import('./features/licitacoes/licitacoes.component').then((m) => m.LicitacoesComponent),
      },
      {
        path: 'almoxarifado',
        loadComponent: () =>
          import('./features/almoxarifado/almoxarifado.component').then(
            (m) => m.AlmoxarifadoComponent,
          ),
      },
      {
        path: 'patrimonio',
        loadComponent: () =>
          import('./features/patrimonio/patrimonio.component').then((m) => m.PatrimonioComponent),
      },
    ],
  },
  { path: '**', redirectTo: 'dashboard' },
];
