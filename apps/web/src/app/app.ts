import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ThemeService } from './core/theme/theme.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet],
  template: '<router-outlet />',
})
export class App {
  // Inicializa o serviço de tema na raiz para aplicar a classe dark-theme ao carregar
  private readonly _theme = inject(ThemeService);
}
