import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';

@Component({
  selector: 'app-shell',
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './shell.component.html',
  styleUrl: './shell.component.css',
})
export class ShellComponent {
  protected readonly auth = inject(AuthService);

  protected readonly links = computed(() =>
    this.auth.user()?.role === 'Analyst'
      ? [
          { path: '/review', label: 'Review queue' },
          { path: '/audit', label: 'Audit log' },
        ]
      : [
          { path: '/overview', label: 'Overview' },
          { path: '/send', label: 'Send money' },
          { path: '/payments', label: 'Payments' },
          { path: '/ask', label: 'Ask' },
        ],
  );
}
