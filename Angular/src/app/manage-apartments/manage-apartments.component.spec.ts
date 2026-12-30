import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { MatDialog } from '@angular/material/dialog';
import { of, Subject, map } from 'rxjs';

import { ManageApartmentsComponent } from './manage-apartments.component';
import { ApartmentsService } from '../shared/apartments.service';
import { environment } from '../../environments/environment';
import { ConfirmDialogComponent } from '../shared/confirm-dialog/confirm-dialog.component';

describe('ManageApartmentsComponent', () => {
  let component: ManageApartmentsComponent;
  let fixture: ComponentFixture<ManageApartmentsComponent>;
  let httpMock: HttpTestingController;
  let dialogOpen: ReturnType<typeof vi.fn>;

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

  beforeEach(async () => {
    dialogOpen = vi.fn().mockReturnValue({ afterClosed: () => of(false) });

    await TestBed.configureTestingModule({
      imports: [ManageApartmentsComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: MatDialog, useValue: { open: dialogOpen } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ManageApartmentsComponent);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    httpMock.expectOne(APARTMENTS_URL).flush(MOCK_APARTMENTS);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('lists the apartments from the backend', () => {
    const rows = component.apartments();

    expect(rows).toEqual([
      { id: 1, number: '101', owner: 'Eduardo', ...CONTRACT_FIELDS },
      { id: 2, number: '201', owner: 'Hilda', ...CONTRACT_FIELDS },
    ]);
  });

  it('openCreateDialog opens the dialog in create mode and re-reads apartments$ on save', () => {
    dialogOpen.mockReturnValue({ afterClosed: () => of(true) });
    const apartmentsService = TestBed.inject(ApartmentsService);
    const getApartmentsSpy = vi.spyOn(apartmentsService, 'getApartments');

    component.openCreateDialog();

    expect(dialogOpen).toHaveBeenCalled();
    const dialogArgs = dialogOpen.mock.calls[0][1];
    expect(dialogArgs.data).toEqual({ apartment: null });
    expect(getApartmentsSpy).toHaveBeenCalledTimes(1);
  });

  it('openEditDialog opens the dialog with the apartment and re-reads apartments$ on save', () => {
    dialogOpen.mockReturnValue({
      afterClosed: () => of(true),
      componentInstance: { contractRequested: new Subject<void>() },
    });
    const apartmentsService = TestBed.inject(ApartmentsService);
    const getApartmentsSpy = vi.spyOn(apartmentsService, 'getApartments');
    const apartment = { id: 2, number: '201', owner: 'Hilda', ...CONTRACT_FIELDS };

    component.openEditDialog(apartment);

    const dialogArgs = dialogOpen.mock.calls[0][1];
    expect(dialogArgs.data).toEqual({ apartment });
    expect(getApartmentsSpy).toHaveBeenCalledTimes(1);
  });

  it('does not refresh when the dialog is closed without saving', () => {
    const apartmentsService = TestBed.inject(ApartmentsService);
    const getApartmentsSpy = vi.spyOn(apartmentsService, 'getApartments');

    component.openCreateDialog();

    expect(getApartmentsSpy).not.toHaveBeenCalled();
  });

  it('refreshes the table with the newly created apartment, following the real dialog save sequencing', () => {
    // Mirrors what ApartmentDialogComponent.save() does: call the real
    // ApartmentsService.createApartment() (which nulls the cache in its own
    // tap) and only close(true) once that completes. MatDialog's real
    // afterClosed() fires from outside NgZone (its close animation runs via
    // runOutsideAngular) - this catches a regression of that zone bug,
    // which the other tests here (stubbing afterClosed with a bare of(true))
    // can't, since they never leave the zone in the first place.
    const apartmentsService = TestBed.inject(ApartmentsService);
    dialogOpen.mockReturnValue({
      afterClosed: () =>
        apartmentsService.createApartment('303', 'Nueva', null, 'Arrendado').pipe(map(() => true)),
    });

    component.openCreateDialog();

    const postReq = httpMock.expectOne(APARTMENTS_URL);
    expect(postReq.request.method).toBe('POST');
    postReq.flush({ success: true });
    fixture.detectChanges();

    const updatedApartments = [
      ...MOCK_APARTMENTS,
      { id: 3, name: '303', owner: 'Nueva', ...CONTRACT_FIELDS },
    ];
    const getReq = httpMock.expectOne(APARTMENTS_URL);
    expect(getReq.request.method).toBe('GET');
    getReq.flush(updatedApartments);

    const rows = component.apartments();
    expect(rows).toEqual(
      updatedApartments.map((a) => ({
        id: a.id,
        number: a.name,
        owner: a.owner,
        ...CONTRACT_FIELDS,
      })),
    );
  });

  // 034-ui-flow-polish US2 (FR-018): the in-app confirm dialog, never the browser's window.confirm.
  it('deleteApartment asks in the app dialog, naming the apartment, then DELETEs and refreshes', () => {
    const windowConfirm = vi.spyOn(window, 'confirm');
    dialogOpen.mockReturnValue({ afterClosed: () => of(true) });

    component.deleteApartment({ id: 2, number: '201', owner: 'Hilda', ...CONTRACT_FIELDS });

    const [dialogComponent, config] = dialogOpen.mock.calls[0];
    expect(dialogComponent).toBe(ConfirmDialogComponent);
    expect(config.data).toEqual({
      title: '¿Eliminar el apartamento 201?',
      message: 'Esta acción no se puede deshacer.',
      confirmLabel: 'Eliminar',
      cancelLabel: 'Cancelar',
    });
    expect(windowConfirm).not.toHaveBeenCalled();
    httpMock.expectOne(`${environment.apiUrl}/Apartment/2`).flush(null);

    httpMock.expectOne(APARTMENTS_URL).flush(MOCK_APARTMENTS);

    expect(component.apartments().length).toBe(2);
  });

  it('deleteApartment does nothing when the confirmation is declined or dismissed', () => {
    const windowConfirm = vi.spyOn(window, 'confirm');
    dialogOpen.mockReturnValueOnce({ afterClosed: () => of(false) });
    dialogOpen.mockReturnValueOnce({ afterClosed: () => of(undefined) });

    component.deleteApartment({ id: 2, number: '201', owner: 'Hilda', ...CONTRACT_FIELDS });
    component.deleteApartment({ id: 2, number: '201', owner: 'Hilda', ...CONTRACT_FIELDS });

    httpMock.expectNone(`${environment.apiUrl}/Apartment/2`);
    expect(windowConfirm).not.toHaveBeenCalled();
  });

  it("renders an Estado column with each apartment's status", () => {
    fixture.detectChanges();

    const cells: string[] = Array.from(
      fixture.nativeElement.querySelectorAll('td.mat-column-status'),
    ).map((el) => (el as HTMLElement).textContent?.trim() ?? '');

    expect(cells).toEqual(['Arrendado', 'Arrendado']);
  });

  it('shows "Sin arrendatario" instead of a blank Owner cell for a vacant apartment with no owner', () => {
    component.state.set({
      status: 'ready',
      data: [
        {
          id: 4,
          number: '401',
          owner: '',
          contractStartDate: null,
          hasContract: false,
          contractFileName: null,
          status: 'No arrendado',
        },
      ],
    });
    fixture.detectChanges();

    const ownerCell = fixture.nativeElement.querySelector('td.mat-column-owner') as HTMLElement;
    expect(ownerCell.textContent?.trim()).toBe('Sin arrendatario');
  });

  // 047 T011 (Snyk Code javascript/OR): "Ver contrato" in the edit dialog opens the contract of the row this page holds.
  it("openEditDialog opens the row's contract when the dialog asks for it", () => {
    const contractRequested = new Subject<void>();
    dialogOpen.mockReturnValue({
      afterClosed: () => of(false),
      componentInstance: { contractRequested },
    });
    const viewSpy = vi.spyOn(component, 'viewContract').mockImplementation(() => undefined);
    const apartment = { id: 2, number: '201', owner: 'Hilda', ...CONTRACT_FIELDS };

    component.openEditDialog(apartment);
    contractRequested.next();

    expect(viewSpy).toHaveBeenCalledWith(apartment);
  });

  it('viewContract downloads the contract and opens it in a new tab', () => {
    const objectUrl = 'blob:fake-url';
    vi.spyOn(URL, 'createObjectURL').mockReturnValue(objectUrl);
    const openSpy = vi.spyOn(window, 'open').mockImplementation(() => null);

    component.viewContract({ id: 2, number: '201', owner: 'Hilda', ...CONTRACT_FIELDS });

    httpMock.expectOne(`${environment.apiUrl}/Apartments/2/Contract`).flush(new Blob(['contents']));

    expect(openSpy).toHaveBeenCalledWith(objectUrl, '_blank');
  });

  // 047 T011 (Snyk Code javascript/OR): only the blob: URL made from the downloaded contract is ever opened.
  it('viewContract opens nothing when the object URL is not a blob: URL', () => {
    vi.spyOn(URL, 'createObjectURL').mockReturnValue('https://example.invalid/contract');
    const openSpy = vi.spyOn(window, 'open').mockImplementation(() => null);
    openSpy.mockClear(); // the spy may hold the previous test's call

    component.viewContract({ id: 2, number: '201', owner: 'Hilda', ...CONTRACT_FIELDS });
    httpMock.expectOne(`${environment.apiUrl}/Apartments/2/Contract`).flush(new Blob(['contents']));

    expect(openSpy).not.toHaveBeenCalled();
  });

  // 034-ui-flow-polish US1 FR-006: a reload after a change that fails keeps the table and says so.
  it('keeps the table and shows "No se pudo actualizar." when the reload after a delete fails', () => {
    dialogOpen.mockReturnValue({ afterClosed: () => of(true) });

    component.deleteApartment({ id: 2, number: '201', owner: 'Hilda', ...CONTRACT_FIELDS });
    httpMock.expectOne(`${environment.apiUrl}/Apartment/2`).flush(null);
    httpMock.expectOne(APARTMENTS_URL).flush('boom', { status: 500, statusText: 'Server Error' });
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

  it('search and filter narrow the table and show "N de M"; no matches offers "Limpiar búsqueda", which resets both', () => {
    fixture.detectChanges();
    typeSearch('hil');
    expect(shownRows()).toBe(1);
    expect(page().textContent).toContain('1 de 2');

    chooseFilter('No arrendado');
    expect(shownRows()).toBe(0);
    expect(page().textContent).toContain('Ningún apartamento coincide con la búsqueda.');

    const clear = Array.from(page().querySelectorAll('button')).find(
      (b) => b.textContent?.trim() === 'Limpiar búsqueda',
    ) as HTMLButtonElement;
    clear.click();
    fixture.detectChanges();
    expect(shownRows()).toBe(2);
    expect(component.query()).toEqual({ search: '', filter: 'Todos' });
    expect(page().textContent).not.toContain('de 2');
  });

  it('the search stays applied when the table reloads after a dialog saves', () => {
    fixture.detectChanges();
    typeSearch('hil');
    // The real save sequence (see the create test above): the save clears the cache, then the table reloads.
    const apartmentsService = TestBed.inject(ApartmentsService);
    dialogOpen.mockReturnValue({
      afterClosed: () =>
        apartmentsService
          .createApartment('301', 'Hilario', null, 'Arrendado')
          .pipe(map(() => true)),
    });

    component.openCreateDialog();
    httpMock.expectOne(APARTMENTS_URL).flush({ success: true });
    httpMock
      .expectOne(APARTMENTS_URL)
      .flush([...MOCK_APARTMENTS, { id: 3, name: '301', owner: 'Hilario', ...CONTRACT_FIELDS }]);
    fixture.detectChanges();

    expect(shownRows()).toBe(2);
    expect(page().textContent).toContain('2 de 3');
  });
});

// 034-ui-flow-polish US1 FR-005/FR-007: a failed first load shows an error with Reintentar, never the
// "no records" message or an endless spinner.
describe('ManageApartmentsComponent when the load fails', () => {
  let fixture: ComponentFixture<ManageApartmentsComponent>;
  let httpMock: HttpTestingController;
  const APARTMENTS_URL = `${environment.apiUrl}/Apartments`;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ManageApartmentsComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: MatDialog, useValue: { open: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ManageApartmentsComponent);
    httpMock = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    httpMock.expectOne(APARTMENTS_URL).flush('boom', { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('shows the error state with Reintentar instead of the empty message or a spinner', () => {
    const el: HTMLElement = fixture.nativeElement;
    const alert = el.querySelector('[role="alert"]');
    expect(alert?.textContent).toContain('No se pudieron cargar los apartamentos.');
    expect(alert?.querySelector('button')?.textContent).toContain('Reintentar');
    expect(el.textContent).not.toContain('Todavía no hay apartamentos registrados.');
    expect(el.querySelector('app-loading-indicator')).toBeNull();
  });

  it('Reintentar re-requests and shows the data; a second click while it runs does not request again', () => {
    const button = (fixture.nativeElement as HTMLElement).querySelector(
      '[role="alert"] button',
    ) as HTMLButtonElement;
    button.click();
    fixture.componentInstance.retry();

    httpMock.expectOne(APARTMENTS_URL).flush([
      {
        id: 1,
        name: '101',
        owner: 'Eduardo',
        contractStartDate: null,
        hasContract: false,
        contractFileName: null,
        status: 'Arrendado',
      },
    ]);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelectorAll('tr.mat-mdc-row').length).toBe(
      1,
    );
  });
});
