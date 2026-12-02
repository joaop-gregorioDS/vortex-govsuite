import { Component, inject } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { ActivatedRoute } from '@angular/router';

@Component({
  selector: 'app-modulo-placeholder',
  standalone: true,
  imports: [MatCardModule, MatIconModule],
  template: `
    <div class="page-header">
      <div>
        <h1>{{ titulo }}</h1>
        <p class="subtitle">{{ subtitulo }}</p>
      </div>
      <span class="badge primary">{{ fase }}</span>
    </div>

    <mat-card class="placeholder-card">
      <mat-icon class="big-icon">{{ icone }}</mat-icon>
      <h2>Módulo estruturado — pronto para a {{ fase }}</h2>
      <p>
        A fundação (autenticação por CPF, segregação de funções SIAFIC, trilha de auditoria e
        cadastros comuns) já está integrada. Próximas entregas previstas para este módulo conforme
        o Termo de Referência:
      </p>
      <ul>
        @for (item of escopo; track item) {
          <li>{{ item }}</li>
        }
      </ul>
    </mat-card>
  `,
  styles: `
    .placeholder-card {
      padding: 28px !important;
      border-radius: 16px !important;
      border: 1px solid var(--mat-sys-outline-variant);

      .big-icon {
        font-size: 40px;
        width: 40px;
        height: 40px;
        color: var(--mat-sys-primary);
      }

      h2 {
        margin: 12px 0 8px;
      }

      p {
        color: var(--mat-sys-on-surface-variant);
        max-width: 720px;
        line-height: 1.6;
      }

      ul {
        margin-top: 12px;
        line-height: 1.8;
      }
    }
  `,
})
export class ModuloPlaceholderComponent {
  private readonly route = inject(ActivatedRoute);
  readonly titulo: string = this.route.snapshot.data['titulo'] ?? 'Módulo';
  readonly subtitulo: string = this.route.snapshot.data['subtitulo'] ?? '';
  readonly fase: string = this.route.snapshot.data['fase'] ?? 'Próxima Fase';
  readonly icone: string = this.route.snapshot.data['icone'] ?? 'construction';
  readonly escopo: string[] = this.route.snapshot.data['escopo'] ?? [];
}
