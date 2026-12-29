import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Language, LanguageService, languages } from './core/language.service';
import { AuthService } from './core/auth.service';
import { NotificationService } from './core/notification.service';
import { RouteDraftService } from './core/route-draft.service';
import { environment } from '../environments/environment';

@Component({
  imports: [RouterOutlet, RouterLink, RouterLinkActive, TranslocoPipe],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  protected readonly language = inject(LanguageService);
  protected readonly auth = inject(AuthService);
  protected readonly notifications = inject(NotificationService);
  protected readonly draft = inject(RouteDraftService);
  protected readonly languages = languages;
  protected readonly demo = environment.demo;

  protected use(language: Language): void {
    this.language.use(language);
  }
}
