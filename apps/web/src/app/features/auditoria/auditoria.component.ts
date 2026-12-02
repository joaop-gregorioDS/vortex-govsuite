import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatTabsModule } from '@angular/material/tabs';
import { AccessHistoryDto, AuditLogDto, GovApiService } from '../../core/api/gov-api.service';

@Component({
  selector: 'app-auditoria',
  standalone: true,
  imports: [DatePipe, MatTabsModule, MatCardModule],
  template: `
    <div class="page-header">
      <div>
        <h1>Auditoria SIAFIC</h1>
        <p class="subtitle">
          Trilha imutável de operações (Decreto 10.540/2020, art. 12 e art. 14 §2º) e histórico de acessos (art. 11 §4º–§5º).
        </p>
      </div>
    </div>

    <mat-tab-group>
      <mat-tab label="Log de Operações">
        <div class="tab-body">
          @if (erro()) {
            <mat-card class="warn-card">{{ erro() }}</mat-card>
          } @else {
            <div class="table-wrap">
              <table class="gov-table">
                <thead>
                  <tr>
                    <th>Data / Hora</th>
                    <th>CPF</th>
                    <th>Usuário</th>
                    <th>Operação</th>
                    <th>Entidade</th>
                    <th>ID Registro</th>
                  </tr>
                </thead>
                <tbody>
                  @for (log of logs(); track log.id) {
                    <tr>
                      <td>{{ log.occurredAt | date: 'dd/MM/yyyy HH:mm:ss' }}</td>
                      <td><code>{{ log.userCpf }}</code></td>
                      <td>{{ log.userName ?? '—' }}</td>
                      <td><span class="badge primary">{{ log.operation }}</span></td>
                      <td>{{ log.entityName }}</td>
                      <td><code>{{ log.entityId }}</code></td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </div>
      </mat-tab>

      <mat-tab label="Concessão e Revogação de Acessos">
        <div class="tab-body">
          <div class="table-wrap">
            <table class="gov-table">
              <thead>
                <tr>
                  <th>Data / Hora</th>
                  <th>CPF Alvo</th>
                  <th>Ação</th>
                  <th>Detalhes</th>
                  <th>Executado por (CPF)</th>
                </tr>
              </thead>
              <tbody>
                @for (h of acessos(); track h.id) {
                  <tr>
                    <td>{{ h.occurredAt | date: 'dd/MM/yyyy HH:mm:ss' }}</td>
                    <td><code>{{ h.targetUserCpf }}</code></td>
                    <td>
                      <span class="badge" [class.ok]="h.action === 'GRANTED'" [class.warn]="h.action === 'REVOKED'">
                        {{ h.action }}
                      </span>
                    </td>
                    <td>{{ h.details ?? '—' }}</td>
                    <td><code>{{ h.performedByCpf }}</code></td>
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
    .tab-body {
      padding-top: 18px;
    }

    .warn-card {
      padding: 16px !important;
      border-radius: 12px !important;
      background: #fef3c7;
      color: #92400e;
    }
  `,
})
export class AuditoriaComponent implements OnInit {
  private readonly api = inject(GovApiService);
  readonly logs = signal<AuditLogDto[]>([]);
  readonly acessos = signal<AccessHistoryDto[]>([]);
  readonly erro = signal<string | null>(null);

  ngOnInit(): void {
    this.api.getAuditLogs().subscribe({
      next: (res) => this.logs.set(res.items),
      error: () => this.erro.set('Seu perfil atual não tem permissão para consultar logs de auditoria (restrito a Admin, Contador e Controle Interno).'),
    });

    this.api.getAccessHistory().subscribe({
      next: (res) => this.acessos.set(res.items),
      error: () => {},
    });
  }
}
