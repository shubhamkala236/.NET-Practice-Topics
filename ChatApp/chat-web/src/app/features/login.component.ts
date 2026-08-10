import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../core/auth.service';

@Component({
  selector: 'app-login',
  template: `
    <div class="login">
      <h1>Sign in</h1>

      <label>
        Email
        <input type="email" [value]="email()"
               (input)="email.set($any($event.target).value)" />
      </label>

      <label>
        Password
        <input type="password" [value]="password()"
               (input)="password.set($any($event.target).value)"
               (keyup.enter)="submit()" />
      </label>

      @if (error()) {
        <p class="error">{{ error() }}</p>
      }

      <button (click)="submit()" [disabled]="busy()">
        {{ busy() ? 'Signing in…' : 'Sign in' }}
      </button>
    </div>
  `,
  styles: `
    .login { max-width: 20rem; margin: 4rem auto; display: grid; gap: 1rem; }
    label { display: grid; gap: 0.25rem; }
    input { padding: 0.5rem; font: inherit; }
    button { padding: 0.6rem; font: inherit; cursor: pointer; }
    .error { color: #b00020; margin: 0; }
  `
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly email = signal('');
  readonly password = signal('');
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);

  async submit(): Promise<void> {
    if (this.busy()) return;

    this.busy.set(true);
    this.error.set(null);

    try {
      await this.auth.login(this.email(), this.password());
      await this.router.navigate(['/chat']);
    } catch {
      this.error.set('Sign in failed. Check your email and password.');
    } finally {
      this.busy.set(false);
    }
  }
}