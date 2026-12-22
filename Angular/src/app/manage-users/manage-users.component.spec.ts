import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { MatDialog } from '@angular/material/dialog';
import { of, map } from 'rxjs';

import { ManageUsersComponent } from './manage-users.component';
import { UsersService } from '../shared/users.service';
import { environment } from '../../environments/environment';
import { ConfirmDialogComponent } from '../shared/confirm-dialog/confirm-dialog.component';

describe('ManageUsersComponent', () => {
  let component: ManageUsersComponent;
  let fixture: ComponentFixture<ManageUsersComponent>;
  let httpMock: HttpTestingController;
  let dialogOpen: ReturnType<typeof vi.fn>;

  const USERS_URL = `${environment.apiUrl}/Users`;
  const APARTMENTS_URL = `${environment.apiUrl}/Apartments`;
  const CONTRACT_FIELDS = {
    contractStartDate: null,
    hasContract: false,
    contractFileName: null,
    status: 'Arrendado' as const,
  };
  const MOCK_APARTMENTS = [
    { id: 1, name: '101', owner: 'Eduardo', ...CONTRACT_FIELDS },
    { id: 2, name: '201', owner: 'Hilda', ...CONTRACT_FIELDS },
  ];
  const MOCK_USERS = [
    { id: 1, username: 'admin', role: 'Admin', apartmentId: null },
    { id: 2, username: 'owner101', role: 'ApartmentOwner', apartmentId: 1 },
  ];

  beforeEach(async () => {
    dialogOpen = vi.fn().mockReturnValue({ afterClosed: () => of(false) });

    await TestBed.configureTestingModule({
      imports: [ManageUsersComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: MatDialog, useValue: { open: dialogOpen } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ManageUsersComponent);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    httpMock.expectOne(USERS_URL).flush(MOCK_USERS);
    httpMock.expectOne(APARTMENTS_URL).flush(MOCK_APARTMENTS);
    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('lists the users from the backend', () => {
    expect(component.users()).toEqual(MOCK_USERS);
  });

  it('apartmentNumber resolves an ApartmentOwner apartmentId to its number', () => {
    expect(component.apartmentNumber(1)).toBe('101');
  });

  it('apartmentNumber returns a dash for an Admin (no apartment)', () => {
    expect(component.apartmentNumber(null)).toBe('—');
  });

  it('openCreateDialog opens the dialog in create mode and re-reads users$ on save', () => {
    dialogOpen.mockReturnValue({ afterClosed: () => of(true) });
    const usersService = TestBed.inject(UsersService);
    const getUsersSpy = vi.spyOn(usersService, 'getUsers');

    component.openCreateDialog();

    expect(dialogOpen).toHaveBeenCalled();
    const dialogArgs = dialogOpen.mock.calls[0][1];
    expect(dialogArgs.data).toEqual({ user: null });
    expect(getUsersSpy).toHaveBeenCalledTimes(1);
  });

  it('openEditDialog opens the dialog with the user and re-reads users$ on save', () => {
    dialogOpen.mockReturnValue({ afterClosed: () => of(true) });
    const usersService = TestBed.inject(UsersService);
    const getUsersSpy = vi.spyOn(usersService, 'getUsers');
    const user = MOCK_USERS[1];

    component.openEditDialog(user);

    const dialogArgs = dialogOpen.mock.calls[0][1];
    expect(dialogArgs.data).toEqual({ user });
    expect(getUsersSpy).toHaveBeenCalledTimes(1);
  });

  it('refreshes the table with the newly created user, following the real dialog save sequencing', () => {
    // Mirrors exactly what UserDialogComponent.save() does: call the real
    // UsersService.createUser() (which nulls the cache in its own tap) and
    // only close(true) once that completes - unlike the other tests here,
    // this doesn't shortcut past that sequencing with `of(true)`.
    const usersService = TestBed.inject(UsersService);
    dialogOpen.mockReturnValue({
      afterClosed: () =>
        usersService.createUser('newuser', 'Password1!', 'ApartmentOwner', 1).pipe(map(() => true)),
    });

    component.openCreateDialog();

    const postReq = httpMock.expectOne(USERS_URL);
    expect(postReq.request.method).toBe('POST');
    postReq.flush({ success: true, userId: 3, error: null });
    fixture.detectChanges();

    const updatedUsers = [
      ...MOCK_USERS,
      { id: 3, username: 'newuser', role: 'ApartmentOwner', apartmentId: 1 },
    ];
    const getReq = httpMock.expectOne(USERS_URL);
    expect(getReq.request.method).toBe('GET');
    getReq.flush(updatedUsers);

    expect(component.users()).toEqual(updatedUsers);
  });

  // 034-ui-flow-polish US2 (FR-018): the in-app confirm dialog, never the browser's window.confirm.
  it('deleteUser asks in the app dialog, naming the user, then DELETEs and refreshes', () => {
    const windowConfirm = vi.spyOn(window, 'confirm');
    dialogOpen.mockReturnValue({ afterClosed: () => of(true) });

    component.deleteUser(MOCK_USERS[1]);

    const [dialogComponent, config] = dialogOpen.mock.calls[0];
    expect(dialogComponent).toBe(ConfirmDialogComponent);
    expect(config.data).toEqual({
      title: `¿Eliminar el usuario ${MOCK_USERS[1].username}?`,
      message: 'Esta acción no se puede deshacer.',
      confirmLabel: 'Eliminar',
      cancelLabel: 'Cancelar',
    });
    expect(windowConfirm).not.toHaveBeenCalled();
    httpMock.expectOne(`${environment.apiUrl}/User/2`).flush(null);

    httpMock.expectOne(USERS_URL).flush(MOCK_USERS);

    expect(component.users().length).toBe(2);
  });

  it('deleteUser does nothing when the confirmation is declined or dismissed', () => {
    const windowConfirm = vi.spyOn(window, 'confirm');
    dialogOpen.mockReturnValueOnce({ afterClosed: () => of(false) });
    dialogOpen.mockReturnValueOnce({ afterClosed: () => of(undefined) });

    component.deleteUser(MOCK_USERS[1]);
    component.deleteUser(MOCK_USERS[1]);

    httpMock.expectNone(`${environment.apiUrl}/User/2`);
    expect(windowConfirm).not.toHaveBeenCalled();
  });

  it('deleteUser surfaces the backend error (e.g. deleting your own account) instead of failing silently', () => {
    dialogOpen.mockReturnValue({ afterClosed: () => of(true) });

    component.deleteUser(MOCK_USERS[0]);

    httpMock
      .expectOne(`${environment.apiUrl}/User/1`)
      .flush('You cannot delete your own account', { status: 400, statusText: 'Bad Request' });

    expect(component.deleteError()).toBe('You cannot delete your own account');
  });

  // 034-ui-flow-polish US1 FR-006: a reload after a change that fails keeps the table and says so.
  it('keeps the table and shows "No se pudo actualizar." when the reload after a delete fails', () => {
    dialogOpen.mockReturnValue({ afterClosed: () => of(true) });

    component.deleteUser(MOCK_USERS[1]);
    httpMock.expectOne(`${environment.apiUrl}/User/2`).flush(null);
    httpMock.expectOne(USERS_URL).flush('boom', { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();

    const el: HTMLElement = fixture.nativeElement;
    expect(el.querySelectorAll('tr.mat-mdc-row').length).toBe(2);
    expect(el.textContent).toContain('No se pudo actualizar.');
  });

  // 034-ui-flow-polish US3 (FR-019..FR-025): search, filter, count and "no matches" on the page.
  const page = () => fixture.nativeElement as HTMLElement;
  const shownRows = () => page().querySelectorAll('tr[mat-row]').length;
  const typeSearch = (text: string) => {
    const input = page().querySelector('input[type="search"]') as HTMLInputElement;
    input.value = text;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  };
  const chooseFilter = (label: string) => {
    const button = Array.from(page().querySelectorAll('.list-filter button')).find(
      (b) => b.textContent?.trim() === label,
    ) as HTMLButtonElement;
    button.click();
    fixture.detectChanges();
  };

  it('search and role filter narrow the table and show "N de M"; no matches offers "Limpiar búsqueda"', () => {
    typeSearch('101');
    expect(shownRows()).toBe(1);
    expect(page().textContent).toContain('1 de 2');

    chooseFilter('Administración');
    expect(shownRows()).toBe(0);
    expect(page().textContent).toContain('Ningún usuario coincide con la búsqueda.');

    const clear = Array.from(page().querySelectorAll('button')).find(
      (b) => b.textContent?.trim() === 'Limpiar búsqueda',
    ) as HTMLButtonElement;
    clear.click();
    fixture.detectChanges();
    expect(shownRows()).toBe(2);
    expect(component.query()).toEqual({ search: '', filter: 'Todos' });
  });
});

// 034-ui-flow-polish US1 FR-005/FR-007: a failed first load shows an error with Reintentar.
describe('ManageUsersComponent when the load fails', () => {
  let fixture: ComponentFixture<ManageUsersComponent>;
  let httpMock: HttpTestingController;
  const USERS_URL = `${environment.apiUrl}/Users`;
  const APARTMENTS_URL = `${environment.apiUrl}/Apartments`;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ManageUsersComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: MatDialog, useValue: { open: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ManageUsersComponent);
    httpMock = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    httpMock.expectOne(USERS_URL).flush('boom', { status: 500, statusText: 'Server Error' });
    httpMock.expectOne(APARTMENTS_URL).flush([]);
    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('shows the error state with Reintentar instead of the empty message or a spinner', () => {
    const el: HTMLElement = fixture.nativeElement;
    const alert = el.querySelector('[role="alert"]');
    expect(alert?.textContent).toContain('No se pudieron cargar los usuarios.');
    expect(alert?.querySelector('button')?.textContent).toContain('Reintentar');
    expect(el.textContent).not.toContain('Todavía no hay usuarios registrados.');
    expect(el.querySelector('app-loading-indicator')).toBeNull();
  });

  it('Reintentar re-requests and shows the data; a second click while it runs does not request again', () => {
    const button = (fixture.nativeElement as HTMLElement).querySelector(
      '[role="alert"] button',
    ) as HTMLButtonElement;
    button.click();
    fixture.componentInstance.retry();

    httpMock
      .expectOne(USERS_URL)
      .flush([{ id: 1, username: 'admin', role: 'Admin', apartmentId: null }]);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelectorAll('tr.mat-mdc-row').length).toBe(
      1,
    );
  });
});
