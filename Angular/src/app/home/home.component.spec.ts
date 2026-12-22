import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { of, throwError } from 'rxjs';

import { HomeComponent } from './home.component';
import { AuthService } from '../auth.service';
import { CarteraChargeDto, CarteraDto, CarteraMonthDto } from '../cartera/cartera.service';
import { environment } from '../../environments/environment';
import { MONTH_NAMES } from '../notifications/month-names';
import { NotificationStatus } from '../notifications/notification.model';
import { OwnerPayment } from '../owner-payments/owner-payment.model';
import { OwnerPaymentsService } from '../owner-payments/owner-payments.service';
import { ServiceName } from '../shared/service-name';

describe('HomeComponent', () => {
  let component: HomeComponent;
  let fixture: ComponentFixture<HomeComponent>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [HomeComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(HomeComponent);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    // getActiveNotifications() always resolves Deadlines (the shared-deadline
    // services) and Apartments (to check for any Arriendo contract dates) in
    // parallel; with no contracts set, the Arriendo pass stops there and
    // never fans out to Utilities/Dates/PaymentStatuses.
    httpMock.expectOne(`${environment.apiUrl}/Deadlines`).flush([]);
    httpMock.expectOne(`${environment.apiUrl}/Apartments`).flush([]);
    fixture.detectChanges();

    // currentMonthByService ("Cartera del mes"/"Tus conceptos del mes") fans
    // out to getOwnerPayments() for all 4 tracked services - Utilities/Dates/
    // PaymentStatuses each resolve once (shareReplay-cached across all 4
    // calls); Deadlines/Apartments reuse the empty responses already flushed
    // above via the same caches. All 4 services are pre-seeded so
    // getOrCreateUtility/getOrCreateDate find an existing row instead of
    // falling back to a POST-create round trip this setup doesn't mock.
    const now = new Date();
    httpMock.expectOne(`${environment.apiUrl}/Utilities`).flush([
      { id: 1, name: 'Agua' },
      { id: 2, name: 'Luz' },
      { id: 3, name: 'Gas' },
      { id: 4, name: 'Arriendo' },
    ]);
    httpMock
      .expectOne(`${environment.apiUrl}/Dates`)
      .flush([{ id: 1, month: MONTH_NAMES[now.getMonth()], year: String(now.getFullYear()) }]);
    httpMock.expectOne(`${environment.apiUrl}/PaymentStatuses`).flush([]);
    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should expose the count of active notifications', () => {
    expect(component.pendingNotificationsCount()).toBe(0);
  });

  it('should render 3 quick-access cards', () => {
    const cards = fixture.nativeElement.querySelectorAll('[data-testid="quick-access-card"]');
    expect(cards.length).toBe(3);
  });
});

describe('HomeComponent - admin Cartera del mes shows only the current period', () => {
  let fixture: ComponentFixture<HomeComponent>;
  let httpMock: HttpTestingController;

  const now = new Date();
  const currentMonth = now.getMonth() + 1;
  const currentYear = now.getFullYear();

  const charge = (
    apartmentNumber: string,
    service: string,
    amount: number,
    daysOverdue: number,
    daysUntilDue: number | null,
  ): CarteraChargeDto => ({
    apartmentId: Number(apartmentNumber),
    apartmentNumber,
    owner: 'Owner',
    service,
    isRent: service === 'Arriendo',
    amount,
    dueDate: '2026-12-01T00:00:00Z',
    daysOverdue,
    recorded: true,
    daysUntilDue,
  });

  const period = (
    month: number,
    year: number,
    charges: CarteraChargeDto[] = [],
    upcomingCharges: CarteraChargeDto[] = [],
  ): CarteraMonthDto => ({ month, year, charges, upcomingCharges });

  const responseWithPeriods = (includeCurrentCharges: boolean): CarteraDto => {
    const previousMonth = new Date(currentYear, now.getMonth() - 1, 1);
    const nextMonth = new Date(currentYear, now.getMonth() + 1, 1);
    const periods = [
      period(previousMonth.getMonth() + 1, previousMonth.getFullYear(), [
        charge('101', 'Arriendo', 100000, 30, null),
      ]),
      period(
        currentMonth,
        currentYear,
        includeCurrentCharges ? [charge('101', 'Gas', 42000, 12, null)] : [],
        includeCurrentCharges
          ? [charge('101', 'Agua', 30000, 0, 1), charge('202', 'Luz', 22000, 0, 0)]
          : [],
      ),
      period(nextMonth.getMonth() + 1, nextMonth.getFullYear(), [
        charge('202', 'Gas', 51000, 0, null),
      ]),
      period(currentMonth, currentYear - 1, [charge('303', 'Agua', 18000, 12, null)]),
    ];
    const years = [...new Set(periods.map((item) => item.year))].sort();

    return {
      totalServicios: 0,
      totalArriendo: 0,
      total: 0,
      chargeCount: 0,
      apartmentCount: 0,
      years: years.map((year) => ({
        year,
        months: periods.filter((item) => item.year === year),
      })),
    };
  };

  const setupAdminHome = (response: CarteraDto): ComponentFixture<HomeComponent> => {
    TestBed.configureTestingModule({
      imports: [HomeComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { isAdmin: () => true } },
      ],
    });

    fixture = TestBed.createComponent(HomeComponent);
    httpMock = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    // Wave 1: ActiveNotificationsService's own calls, plus whichever of Apartments/Users fire
    // eagerly alongside them - all empty/short-circuiting, since this suite only cares about
    // carteraData's own GET /admin/cartera, not the hero stats.
    httpMock.expectOne(`${environment.apiUrl}/Deadlines`).flush([]);
    httpMock.expectOne(`${environment.apiUrl}/Apartments`).flush([]);
    httpMock.expectOne(`${environment.apiUrl}/Users`).flush([]);
    fixture.detectChanges();

    // Wave 2: currentMonthByService's own fan-out (now owner-only, but still unconditional) -
    // Utilities/Dates/PaymentStatuses each resolve once, pre-seeded so nothing falls back to a
    // POST-create round trip this setup doesn't mock.
    httpMock.expectOne(`${environment.apiUrl}/Utilities`).flush([
      { id: 1, name: 'Agua' },
      { id: 2, name: 'Luz' },
      { id: 3, name: 'Gas' },
      { id: 4, name: 'Arriendo' },
    ]);
    httpMock
      .expectOne(`${environment.apiUrl}/Dates`)
      .flush([{ id: 1, month: MONTH_NAMES[now.getMonth()], year: String(now.getFullYear()) }]);
    httpMock.expectOne(`${environment.apiUrl}/PaymentStatuses`).flush([]);
    fixture.detectChanges();

    // Wave 3: carteraData's all-period API response.
    httpMock.expectOne(`${environment.apiUrl}/admin/cartera`).flush(response);
    fixture.detectChanges();
    return fixture;
  };

  afterEach(() => httpMock.verify());

  it('includes only current-month overdue and upcoming charges, preserving separate services', () => {
    fixture = setupAdminHome(responseWithPeriods(true));
    const rows = fixture.componentInstance.carteraDelMes();
    expect(rows.map((row) => `${row.apartment} ${row.service}`).sort()).toEqual([
      '101 Agua',
      '101 Gas',
      '202 Luz',
    ]);

    expect(rows.find((row) => row.service === 'Gas')).toMatchObject({
      apartment: '101',
      status: 'overdue',
      amount: 42000,
      dueDate: new Date('2026-12-01T00:00:00Z'),
    });
    expect(rows.find((row) => row.service === 'Agua')).toMatchObject({
      apartment: '101',
      status: 'due-soon',
      amount: 30000,
    });
    expect(rows.find((row) => row.service === 'Luz')).toMatchObject({
      apartment: '202',
      status: 'due-today',
      amount: 22000,
    });
  });

  describe('HomeComponent - tenant Home due-date display', () => {
    let fixture: ComponentFixture<HomeComponent>;
    let httpMock: HttpTestingController;

    const now = new Date();
    const paymentFor = (
      service: ServiceName,
      dueDate: Date,
      amount: string | null,
    ): OwnerPayment & { status: NotificationStatus } => ({
      apartmentId: 1,
      apartment: '101',
      owner: 'Tenant',
      service,
      month: now.getMonth() + 1,
      year: now.getFullYear(),
      paid: false,
      dueDate,
      status: 'not-due',
      amount,
    });

    beforeEach(() => {
      const rowsByService = new Map<ServiceName, OwnerPayment & { status: NotificationStatus }>([
        ['Agua', paymentFor('Agua', new Date(9999, 11, 31), null)],
        ['Luz', paymentFor('Luz', new Date(2031, 1, 3), '52000')],
      ]);

      TestBed.configureTestingModule({
        imports: [HomeComponent],
        providers: [
          provideRouter([]),
          provideHttpClient(),
          provideHttpClientTesting(),
          { provide: AuthService, useValue: { isAdmin: () => false } },
          {
            provide: OwnerPaymentsService,
            useValue: {
              getOwnerPayments: (service: ServiceName) => {
                const row = rowsByService.get(service);
                return of(row ? [row] : []);
              },
            },
          },
        ],
      });

      fixture = TestBed.createComponent(HomeComponent);
      httpMock = TestBed.inject(HttpTestingController);
      fixture.detectChanges();

      httpMock.expectOne(`${environment.apiUrl}/Deadlines`).flush([]);
      httpMock.expectOne(`${environment.apiUrl}/Apartments`).flush([]);
      fixture.detectChanges();
    });

    afterEach(() => httpMock.verify());

    it('displays unset due dates as Por definir while preserving real dates and row details', () => {
      const rows = fixture.nativeElement.querySelectorAll('tr.mat-mdc-row');

      expect(rows).toHaveLength(2);
      expect(rows[0].cells[0].textContent.trim()).toBe('Agua');
      expect(rows[0].cells[2].textContent.trim()).toBe('Por definir');
      expect(rows[0].cells[3].textContent.trim()).toBe('No vence aún');
      expect(rows[0].cells[4].textContent.trim()).toBe('No definido');

      expect(rows[1].cells[0].textContent.trim()).toBe('Luz');
      expect(rows[1].cells[2].textContent.trim()).toBe('03/02/2031');
      expect(rows[1].cells[3].textContent.trim()).toBe('No vence aún');
      expect(rows[1].cells[4].textContent.trim()).not.toBe('No definido');
      expect(fixture.nativeElement.textContent).not.toContain('31/12/9999');
    });

    // 034-ui-flow-polish US4 (FR-013): the column with "Apto 304" values is headed "Apartamento", not "Servicio".
    it('heads the apartment column "Apartamento"', () => {
      const headers = [...fixture.nativeElement.querySelectorAll('th.mat-mdc-header-cell')].map(
        (th: HTMLElement) => th.textContent?.trim(),
      );
      expect(headers[1]).toBe('Apartamento');
      expect(headers).not.toContain('Servicio');
    });
  });

  // 034-ui-flow-polish US1: a tenant whose "Tus conceptos del mes" fails sees the error with Reintentar.
  describe('HomeComponent - tenant conceptos load failure', () => {
    let fixture: ComponentFixture<HomeComponent>;
    let httpMock: HttpTestingController;
    let fail = true;

    beforeEach(() => {
      fail = true;
      TestBed.configureTestingModule({
        imports: [HomeComponent],
        providers: [
          provideRouter([]),
          provideHttpClient(),
          provideHttpClientTesting(),
          { provide: AuthService, useValue: { isAdmin: () => false } },
          {
            provide: OwnerPaymentsService,
            useValue: {
              getOwnerPayments: () =>
                fail ? throwError(() => new HttpErrorResponse({ status: 0 })) : of([]),
            },
          },
        ],
      });

      fixture = TestBed.createComponent(HomeComponent);
      httpMock = TestBed.inject(HttpTestingController);
      fixture.detectChanges();
      httpMock.expectOne(`${environment.apiUrl}/Deadlines`).flush([]);
      httpMock.expectOne(`${environment.apiUrl}/Apartments`).flush([]);
      fixture.detectChanges();
    });

    afterEach(() => httpMock.verify());

    it('shows the error state with Reintentar, and Reintentar loads the table', () => {
      const el: HTMLElement = fixture.nativeElement;
      expect(el.querySelector('[role="alert"]')?.textContent).toContain(
        'No se pudieron cargar tus conceptos del mes.',
      );

      fail = false;
      (el.querySelector('[role="alert"] button') as HTMLButtonElement).click();
      fixture.detectChanges();

      expect(el.querySelector('[role="alert"]')).toBeNull();
      expect(el.querySelector('table')).not.toBeNull();
    });
  });

  it('shows an empty state instead of historical rows when the current period has no charges', () => {
    fixture = setupAdminHome(responseWithPeriods(false));

    expect(fixture.componentInstance.carteraDelMes()).toEqual([]);
    expect(
      fixture.nativeElement
        .querySelector('[data-testid="cartera-empty-state"]')
        ?.textContent.trim(),
    ).toBe('No hay pagos pendientes para este mes.');
  });

  // 034-ui-flow-polish US1 FR-005/FR-007: a failed Cartera del mes load shows an error with Reintentar.
  it('shows the error state with Reintentar when Cartera del mes fails, and Reintentar loads it again once', () => {
    TestBed.configureTestingModule({
      imports: [HomeComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { isAdmin: () => true } },
      ],
    });
    fixture = TestBed.createComponent(HomeComponent);
    httpMock = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    for (const url of ['Deadlines', 'Apartments', 'Users', 'PaymentStatuses']) {
      httpMock.match(`${environment.apiUrl}/${url}`).forEach((req) => req.flush([]));
    }
    httpMock.match(`${environment.apiUrl}/Utilities`).forEach((req) =>
      req.flush([
        { id: 1, name: 'Agua' },
        { id: 2, name: 'Luz' },
        { id: 3, name: 'Gas' },
        { id: 4, name: 'Arriendo' },
      ]),
    );
    httpMock
      .match(`${environment.apiUrl}/Dates`)
      .forEach((req) =>
        req.flush([{ id: 1, month: MONTH_NAMES[now.getMonth()], year: String(now.getFullYear()) }]),
      );
    httpMock.match(`${environment.apiUrl}/PaymentStatuses`).forEach((req) => req.flush([]));
    httpMock
      .expectOne(`${environment.apiUrl}/admin/cartera`)
      .flush('boom', { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();

    const el: HTMLElement = fixture.nativeElement;
    const alert = el.querySelector('[role="alert"]');
    expect(alert?.textContent).toContain('No se pudo cargar la cartera del mes.');
    expect(el.querySelector('[data-testid="cartera-empty-state"]')).toBeNull();

    (alert?.querySelector('button') as HTMLButtonElement).click();
    fixture.componentInstance.retry();
    httpMock.expectOne(`${environment.apiUrl}/admin/cartera`).flush(responseWithPeriods(true));
    fixture.detectChanges();

    expect(el.querySelector('[role="alert"]')).toBeNull();
    expect(el.querySelectorAll('tr.mat-mdc-row').length).toBe(3);
  });
});
