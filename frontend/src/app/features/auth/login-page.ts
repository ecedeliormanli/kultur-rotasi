import { Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { AuthService } from '../../core/auth.service';
import { demoAdmin } from '../../demo/demo-events';
import { environment } from '../../../environments/environment';

/** Sign in or create an account. After success the user returns to the page that asked for it. */
@Component({
  selector: 'app-login-page',
  imports: [TranslocoPipe],
  templateUrl: './login-page.html',
  styleUrl: './login-page.scss',
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly query = inject(ActivatedRoute).snapshot.queryParamMap;

  protected readonly mode = signal<'login' | 'register'>('login');
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly expired = this.query.has('expired');
  protected readonly demoAdmin = environment.demo ? demoAdmin : null;

  protected submit(form: HTMLFormElement): void {
    const value = (name: string) => (form.elements.namedItem(name) as HTMLInputElement).value;
    const request =
      this.mode() === 'login'
        ? this.auth.login(value('email'), value('password'))
        : this.auth.register(value('displayName'), value('email'), value('password'));

    this.busy.set(true);
    this.error.set(null);
    request.subscribe({
      next: () => void this.router.navigateByUrl(this.query.get('returnUrl') ?? '/'),
      error: (error: HttpErrorResponse) => {
        this.busy.set(false);
        this.error.set(
          error.status === 401
            ? 'auth.wrongPassword'
            : error.status === 409
              ? 'auth.emailTaken'
              : error.status === 400
                ? 'auth.invalid'
                : 'errors.api',
        );
      },
    });
  }

  protected switchMode(): void {
    this.mode.update((mode) => (mode === 'login' ? 'register' : 'login'));
    this.error.set(null);
  }
}
