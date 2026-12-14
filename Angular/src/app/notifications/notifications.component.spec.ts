import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';

import { NotificationsComponent } from './notifications.component';
import { environment } from '../../environments/environment';

const UTILITIES_URL = `${environment.apiUrl}/Utilities`;
const DATES_URL = `${environment.apiUrl}/Dates`;
const APARTMENTS_URL = `${environment.apiUrl}/Apartments`;
const DEADLINES_URL = `${environment.apiUrl}/Deadlines`;
const PAYMENT_STATUSES_URL = `${environment.apiUrl}/PaymentStatuses`;

const MOCK_APARTMENTS = [
  { id: 1, name: '101', owner: 'TBD' },
  { id: 2, name: '201', owner: 'Bryan' },
];

describe('NotificationsComponent', () => {
  let component: NotificationsComponent;
  let fixture: ComponentFixture<NotificationsComponent>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [NotificationsComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(NotificationsComponent);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    httpMock
      .expectOne(DEADLINES_URL)
      .flush([{ id: 1, utilityId: 1, dateId: 1, dueDate: '2026-01-15T00:00:00' }]);
    httpMock.expectOne(UTILITIES_URL).flush([{ id: 1, name: 'Agua' }]);
    httpMock.expectOne(DATES_URL).flush([{ id: 1, month: 'Enero', year: '2026' }]);
    httpMock.expectOne(APARTMENTS_URL).flush(MOCK_APARTMENTS);
    httpMock.expectOne(PAYMENT_STATUSES_URL).flush([]);
    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should group active notifications by apartment, one group per apartment', async () => {
    const groups = await new Promise<{ apartment: string }[]>((resolve) =>
      resolve(component.groups() as never),
    );
    expect(groups.length).toBe(2);
    const apartments = groups.map((g) => g.apartment);
    expect(new Set(apartments).size).toBe(apartments.length);
  });

  it('should sub-group each apartment by month/year', async () => {
    const groups = await new Promise<
      { periods: { month: number; year: number; items: { month: number; year: number }[] }[] }[]
    >((resolve) => resolve(component.groups() as never));
    const groupWithPeriods = groups.find((g) => g.periods.length > 0);
    expect(groupWithPeriods).toBeTruthy();
    for (const period of groupWithPeriods!.periods) {
      expect(period.items.every((i) => i.month === period.month && i.year === period.year)).toBe(
        true,
      );
    }
  });

  it('should render exactly one row per active notification across all groups', () => {
    const rows = fixture.nativeElement.querySelectorAll('[data-testid="notification-row"]');
    expect(rows.length).toBe(2);
  });

  it('should render one worst-status badge per apartment card', async () => {
    const groups = await new Promise<unknown[]>((resolve) => resolve(component.groups() as never));
    fixture.detectChanges();
    const badges = fixture.nativeElement.querySelectorAll('.apartment-card-head app-status-chip');
    expect(badges.length).toBe(groups.length);
  });

  it("should pick the apartment's most urgent status as worstStatus, not just the first item", async () => {
    const groups = await new Promise<
      { worstStatus: string; periods: { items: { status: string }[] }[] }[]
    >((resolve) => resolve(component.groups() as never));
    for (const group of groups) {
      const statuses = group.periods.flatMap((p) => p.items.map((i) => i.status));
      const severity: Record<string, number> = {
        overdue: 0,
        'due-today': 1,
        'due-soon': 2,
        'not-due': 3,
        paid: 4,
      };
      const expectedWorst = statuses.reduce((worst, s) =>
        severity[s] < severity[worst] ? s : worst,
      );
      expect(group.worstStatus).toBe(expectedWorst);
    }
  });
});

// 034-ui-flow-polish US1 FR-005/FR-007: a failed load shows an error with Reintentar.
describe('NotificationsComponent when the load fails', () => {
  let component: NotificationsComponent;
  let fixture: ComponentFixture<NotificationsComponent>;
  let httpMock: HttpTestingController;

  function failLoad(): void {
    httpMock.expectOne(DEADLINES_URL).flush('boom', { status: 500, statusText: 'Server Error' });
    httpMock
      .match(() => true)
      .forEach(
        (req) =>
          !req.cancelled && req.flush(req.request.url === APARTMENTS_URL ? MOCK_APARTMENTS : []),
      );
  }

  // Lookups the services cache (apartments, utilities, dates) may not be requested again on the retry.
  function succeedLoad(): void {
    httpMock
      .expectOne(DEADLINES_URL)
      .flush([{ id: 1, utilityId: 1, dateId: 1, dueDate: '2026-01-15T00:00:00' }]);
    httpMock.match(UTILITIES_URL).forEach((req) => req.flush([{ id: 1, name: 'Agua' }]));
    httpMock
      .match(DATES_URL)
      .forEach((req) => req.flush([{ id: 1, month: 'Enero', year: '2026' }]));
    httpMock.match(APARTMENTS_URL).forEach((req) => req.flush(MOCK_APARTMENTS));
    httpMock.expectOne(PAYMENT_STATUSES_URL).flush([]);
  }

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [NotificationsComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(NotificationsComponent);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    failLoad();
    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('shows the error state with Reintentar instead of "No hay notificaciones pendientes." or a spinner', () => {
    const el: HTMLElement = fixture.nativeElement;
    const alert = el.querySelector('[role="alert"]');
    expect(alert?.textContent).toContain('No se pudieron cargar las notificaciones.');
    expect(alert?.querySelector('button')?.textContent).toContain('Reintentar');
    expect(el.textContent).not.toContain('No hay notificaciones pendientes.');
    expect(el.querySelector('app-loading-indicator')).toBeNull();
  });

  it('Reintentar re-requests and shows the data; a second click while it runs does not request again', () => {
    (
      (fixture.nativeElement as HTMLElement).querySelector(
        '[role="alert"] button',
      ) as HTMLButtonElement
    ).click();
    component.retry();
    succeedLoad();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelectorAll('[data-testid="notification-row"]').length).toBe(
      2,
    );
  });
});
