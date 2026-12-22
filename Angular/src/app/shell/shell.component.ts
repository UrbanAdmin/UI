import { Component, NgZone } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { AsyncPipe } from '@angular/common';
import { BreakpointObserver, Breakpoints } from '@angular/cdk/layout';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatSidenav, MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { AuthService } from '../auth.service';
import { BrandMarkComponent } from '../shared/brand-mark/brand-mark.component';
import { LOGOUT_REQUEST, confirmAction } from '../shared/confirm-dialog/confirm';

interface NavLink {
  path: string;
  label: string;
  icon: string;
  adminOnly?: boolean;
}

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [
    AsyncPipe,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
    MatButtonModule,
    MatIconModule,
    MatListModule,
    MatSidenavModule,
    MatToolbarModule,
    BrandMarkComponent,
  ],
  templateUrl: './shell.component.html',
  styleUrl: './shell.component.css',
})
export class ShellComponent {
  readonly navLinks: NavLink[] = [
    { path: '/', label: 'Inicio', icon: 'home' },
    { path: '/counter-utilities', label: 'Lecturas', icon: 'speed' },
    { path: '/payments', label: 'Pagos', icon: 'payments' },
    { path: '/notifications', label: 'Notificaciones', icon: 'notifications' },
    { path: '/apartments', label: 'Apartamentos', icon: 'apartment', adminOnly: true },
    { path: '/users', label: 'Usuarios', icon: 'people', adminOnly: true },
  ];

  readonly isMobile$: Observable<boolean>;

  constructor(
    private breakpointObserver: BreakpointObserver,
    private authService: AuthService,
    private router: Router,
    private dialog: MatDialog,
    private ngZone: NgZone,
  ) {
    this.isMobile$ = this.breakpointObserver
      .observe(Breakpoints.Handset)
      .pipe(map((result) => result.matches));
  }

  get username(): string | null {
    return this.authService.getUsername();
  }

  get isAdmin(): boolean {
    return this.authService.isAdmin();
  }

  /** 034-ui-flow-polish US2 (FR-018): asks first, with the mobile app's words. */
  logout(): void {
    confirmAction(this.dialog, LOGOUT_REQUEST).subscribe((confirmed) => {
      if (!confirmed) {
        return;
      }
      // afterClosed() can emit outside the zone (see manage-apartments); navigate inside it.
      this.ngZone.run(() => {
        this.authService.logout();
        this.router.navigate(['/login']);
      });
    });
  }

  closeIfOver(sidenav: MatSidenav): void {
    if (sidenav.mode === 'over') {
      sidenav.close();
    }
  }
}
