import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth.service';

@Component({
  selector: 'app-shell',
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    MatToolbarModule,
    MatSidenavModule,
    MatListModule,
    MatIconModule,
    MatButtonModule,
  ],
  templateUrl: './shell.html',
  styleUrl: './shell.css',
})
export class Shell {
  protected readonly auth = inject(AuthService);

  protected readonly links = [
    { path: '/documents', label: 'Documents', icon: 'description' },
    { path: '/site-keys', label: 'Site keys', icon: 'key' },
    { path: '/order-status', label: 'Order status', icon: 'local_shipping' },
    { path: '/conversations', label: 'Conversations', icon: 'forum' },
    { path: '/usage', label: 'Usage', icon: 'bar_chart' },
    { path: '/chat', label: 'Test chat', icon: 'chat' },
  ];
}
