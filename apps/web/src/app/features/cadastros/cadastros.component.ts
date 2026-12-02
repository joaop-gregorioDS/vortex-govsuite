import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatTabsModule } from '@angular/material/tabs';
import { ContaPcaspDto, CredorDto, GovApiService, OrgaoDto } from '../../core/api/gov-api.service';

@Component({
  selector: 'app-cadastros',
  standalone: true,
  imports: [
    FormsModule,
    MatTabsModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatCheckboxModule,
  ],
  template: `
    <div class="page-header">
      <div>
        <h1>Cadastros Comuns</h1>
        <p class="subtitle">
          Base única compartilhada entre Contabilidade, Licitações, Almoxarifado e Patrimônio (TR 4.4.13 e 4.7.9).
        </p>
      </div>
    </div>

    <mat-tab-group>
      <mat-tab label="Órgãos e Unidades Orçamentárias">
        <div class="tab-body">
          @for (orgao of orgaos(); track orgao.id) {
            <mat-card class="orgao-card">
              <div class="orgao-head">
                <span class="badge primary">{{ orgao.codigo }}</span>
                <strong>{{ orgao.nome }}</strong>
                @if (orgao.sigla) {
                  <span class="badge">{{ orgao.sigla }}</span>
                }
              </div>
              <div class="unidades-list">
                @for (u of orgao.unidades; track u.id) {
                  <div class="unidade-row">
                    <code>{{ u.codigo }}</code>
                    <span>{{ u.nome }}</span>
                    <span class="muted">Ordenador: {{ u.ordenadorNome ?? '—' }}</span>
                  </div>
                }
              </div>
            </mat-card>
          }
        </div>
      </mat-tab>

      <mat-tab label="Credores e Fornecedores">
        <div class="tab-body">
          <div class="toolbar-row">
            <mat-form-field appearance="outline" class="search-field">
              <mat-label>Buscar por razão social ou CNPJ/CPF</mat-label>
              <input matInput [(ngModel)]="buscaCredor" (keyup.enter)="carregarCredores()" />
              <mat-icon matSuffix>search</mat-icon>
            </mat-form-field>
            <button mat-flat-button (click)="carregarCredores()">Buscar</button>
          </div>

          <div class="table-wrap">
            <table class="gov-table">
              <thead>
                <tr>
                  <th>Documento</th>
                  <th>Razão Social / Fantasia</th>
                  <th>CNAE</th>
                  <th>Município/UF</th>
                  <th>CRC</th>
                </tr>
              </thead>
              <tbody>
                @for (c of credores(); track c.id) {
                  <tr>
                    <td><code>{{ c.documento }}</code></td>
                    <td>
                      <strong>{{ c.razaoSocial }}</strong>
                      @if (c.nomeFantasia) {
                        <div class="muted">{{ c.nomeFantasia }}</div>
                      }
                    </td>
                    <td>{{ c.cnaePrincipal ?? '—' }}</td>
                    <td>{{ c.municipio ?? '—' }}/{{ c.uf ?? '' }}</td>
                    <td>{{ c.numeroCrc ?? '—' }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>
      </mat-tab>

      <mat-tab label="Plano de Contas (PCASP)">
        <div class="tab-body">
          <div class="toolbar-row">
            <mat-checkbox [(ngModel)]="apenasAnaliticas" (change)="carregarPcasp()">
              Exibir apenas contas analíticas (SIAFIC art. 4º §4º)
            </mat-checkbox>
          </div>

          <div class="table-wrap">
            <table class="gov-table">
              <thead>
                <tr>
                  <th>Código PCASP</th>
                  <th>Título</th>
                  <th>Subsistema</th>
                  <th>Tipo</th>
                </tr>
              </thead>
              <tbody>
                @for (conta of pcasp(); track conta.id) {
                  <tr>
                    <td><code>{{ conta.codigo }}</code></td>
                    <td [style.font-weight]="conta.analitica ? '400' : '700'">{{ conta.titulo }}</td>
                    <td>{{ conta.subsistema ?? '—' }}</td>
                    <td>
                      <span class="badge" [class.ok]="conta.analitica">
                        {{ conta.analitica ? 'Analítica' : 'Sintética' }}
                      </span>
                    </td>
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
      display: flex;
      flex-direction: column;
      gap: 14px;
    }

    .orgao-card {
      padding: 16px !important;
      border-radius: 12px !important;
      border: 1px solid var(--mat-sys-outline-variant);
    }

    .orgao-head {
      display: flex;
      align-items: center;
      gap: 10px;
      margin-bottom: 12px;
    }

    .unidades-list {
      display: flex;
      flex-direction: column;
      gap: 6px;
      padding-left: 10px;
    }

    .unidade-row {
      display: flex;
      flex-wrap: wrap;
      gap: 12px;
      align-items: center;
      font-size: 0.875rem;
    }

    .muted {
      color: var(--mat-sys-on-surface-variant);
      font-size: 0.8rem;
    }

    .toolbar-row {
      display: flex;
      gap: 12px;
      align-items: center;
      flex-wrap: wrap;
    }

    .search-field {
      min-width: 300px;
      flex: 1;
    }
  `,
})
export class CadastrosComponent implements OnInit {
  private readonly api = inject(GovApiService);

  readonly orgaos = signal<OrgaoDto[]>([]);
  readonly credores = signal<CredorDto[]>([]);
  readonly pcasp = signal<ContaPcaspDto[]>([]);

  buscaCredor = '';
  apenasAnaliticas = false;

  ngOnInit(): void {
    this.api.getOrgaos().subscribe((d) => this.orgaos.set(d));
    this.carregarCredores();
    this.carregarPcasp();
  }

  carregarCredores(): void {
    this.api.getCredores(this.buscaCredor).subscribe((res) => this.credores.set(res.items));
  }

  carregarPcasp(): void {
    this.api.getPcasp(this.apenasAnaliticas).subscribe((d) => this.pcasp.set(d));
  }
}
