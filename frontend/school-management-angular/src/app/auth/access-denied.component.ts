import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-access-denied',
  standalone: true,
  imports: [RouterLink],
  template: `<main class="notice"><h1>Access unavailable</h1><p>Your account does not have access to the available student pages.</p><a routerLink="/login">Return to sign in</a></main>`,
  styles: [`.notice { max-width: 620px; margin: 12vh auto; padding: 32px; border: 1px solid #e1e7ef; border-radius: 12px; color: #25364a; } a { color: #245f98; }`],
})
export class AccessDeniedComponent {}
