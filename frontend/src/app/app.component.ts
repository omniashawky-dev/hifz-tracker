import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    @if (auth.user(); as user) {
      <header class="topbar">
        <nav>
          <a routerLink="/students" routerLinkActive="active">Students</a>
          <a routerLink="/revisions" routerLinkActive="active">Revision queue</a>
        </nav>
        <div class="who">
          <span>{{ user.fullName }} · {{ user.role }}</span>
          <button type="button" class="link" (click)="signOut()">Sign out</button>
        </div>
      </header>
    }
    <router-outlet />
  `,
})
export class AppComponent {
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  signOut(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
