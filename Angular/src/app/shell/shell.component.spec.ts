import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';

import { ShellComponent } from './shell.component';
import { AuthService } from '../auth.service';
import { ConfirmDialogComponent } from '../shared/confirm-dialog/confirm-dialog.component';

describe('ShellComponent', () => {
  let component: ShellComponent;
  let fixture: ComponentFixture<ShellComponent>;
  let dialogOpen: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    dialogOpen = vi.fn().mockReturnValue({ afterClosed: () => of(false) });

    await TestBed.configureTestingModule({
      imports: [ShellComponent],
      providers: [provideRouter([]), { provide: MatDialog, useValue: { open: dialogOpen } }],
    }).compileComponents();

    fixture = TestBed.createComponent(ShellComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render all 4 nav links', () => {
    // Home, Lecturas, Pagos, Notificaciones - the two adminOnly links (Apartamentos, Usuarios)
    // stay hidden for this test's un-authenticated AuthService (role null, isAdmin() false).
    // Gas billing lives inside Lecturas (its Servicio pill), not a separate nav entry.
    const links = fixture.nativeElement.querySelectorAll('[data-testid="nav-link"]');
    expect(links.length).toBe(4);
  });

  // 034-ui-flow-polish US4 (FR-013): the first link reads in Spanish.
  it('names the first nav link "Inicio"', () => {
    const first = fixture.nativeElement.querySelector('[data-testid="nav-link"]');
    expect(first.textContent).toContain('Inicio');
    expect(first.textContent).not.toContain('Home');
  });

  it('should render a logout action', () => {
    const logout = fixture.nativeElement.querySelector('[data-testid="logout"]');
    expect(logout).toBeTruthy();
  });

  // 034-ui-flow-polish US2 (FR-018): Salir asks first, with the same words as the mobile app.
  it('asks for confirmation before signing out', () => {
    const logoutSpy = vi.spyOn(TestBed.inject(AuthService), 'logout');

    (fixture.nativeElement.querySelector('[data-testid="logout"]') as HTMLElement).click();

    expect(dialogOpen).toHaveBeenCalledTimes(1);
    const [component, config] = dialogOpen.mock.calls[0];
    expect(component).toBe(ConfirmDialogComponent);
    expect(config.data).toEqual({
      title: '¿Cerrar sesión?',
      message: 'Tendrás que ingresar de nuevo para ver tus pagos y avisos.',
      confirmLabel: 'Cerrar sesión',
      cancelLabel: 'Cancelar',
    });
    expect(logoutSpy).not.toHaveBeenCalled();
  });

  it('signs out only when the confirmation says yes', () => {
    const logoutSpy = vi.spyOn(TestBed.inject(AuthService), 'logout');
    dialogOpen.mockReturnValue({ afterClosed: () => of(true) });

    component.logout();

    expect(logoutSpy).toHaveBeenCalledTimes(1);
  });

  it('stays signed in when the confirmation is dismissed (Escape gives undefined)', () => {
    const logoutSpy = vi.spyOn(TestBed.inject(AuthService), 'logout');
    dialogOpen.mockReturnValue({ afterClosed: () => of(undefined) });

    component.logout();

    expect(logoutSpy).not.toHaveBeenCalled();
  });
});
