import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';

import { ReadingsService } from './readings.service';
import { CounterUtilityDto } from './counter-utility.model';
import { environment } from '../../environments/environment';

const UTILITIES_URL = `${environment.apiUrl}/Utilities`;
const DATES_URL = `${environment.apiUrl}/Dates`;
const COUNTER_UTILITIES_URL = `${environment.apiUrl}/CounterUtilities`;
const INVOICES_URL = `${environment.apiUrl}/Invoices`;
const BILLING_PERIODS_URL = `${environment.apiUrl}/Utilities/1/BillingPeriods`;

const MONTH_NAMES_ES = [
  'Enero',
  'Febrero',
  'Marzo',
  'Abril',
  'Mayo',
  'Junio',
  'Julio',
  'Agosto',
  'Septiembre',
  'Octubre',
  'Noviembre',
  'Diciembre',
];

const FULL_YEAR_DATES = Array.from({ length: 12 }, (_, i) => ({
  id: i + 1,
  month: MONTH_NAMES_ES[i],
  year: '2026',
}));

// A utility with no UtilityBillingCycle gets one plain calendar-month period
// per month from GetUtilityBillingPeriods (today's default behavior) - the
// same 12-row shape getReadings produced before this feature existed.
const DEFAULT_MONTHLY_PERIODS = Array.from({ length: 12 }, (_, i) => ({
  anchorMonth: i + 1,
  anchorYear: 2026,
  secondMonth: null,
  secondYear: null,
  label: `${MONTH_NAMES_ES[i]} 2026`,
}));

function flushDefaultBillingPeriods(httpMock: HttpTestingController): void {
  httpMock
    .expectOne((r) => r.url === BILLING_PERIODS_URL)
    .flush({ utilityId: 1, periods: DEFAULT_MONTHLY_PERIODS });
}

describe('ReadingsService', () => {
  let service: ReadingsService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ReadingsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('getReadings returns 12 months, gap-filled with null counter/fee/evidence where no CounterUtility row matches', () => {
    let result:
      | {
          month: number;
          counter: string | null;
          fee: string | null;
          evidenceFileName: string | null;
        }[]
      | undefined;

    service.getReadings(1, 'Agua', 2026).subscribe((rows) => (result = rows));

    httpMock.expectOne(UTILITIES_URL).flush([{ id: 1, name: 'Agua' }]);
    flushDefaultBillingPeriods(httpMock);
    httpMock.expectOne(DATES_URL).flush(FULL_YEAR_DATES);
    const counterUtilities: CounterUtilityDto[] = [
      {
        id: 1,
        apartmentId: 1,
        utilityId: 1,
        dateId: 3,
        invoiceId: 1,
        counter: '1520',
        difference: '15',
        fee: '12500',
        photoFileName: 'medidor.jpg',
      },
    ];
    httpMock.expectOne(COUNTER_UTILITIES_URL).flush(counterUtilities);

    expect(result?.length).toBe(12);
    expect(result?.find((r) => r.month === 3)?.counter).toBe('1520');
    expect(result?.find((r) => r.month === 3)?.fee).toBe('12500');
    // Evidencia reflects the backend's stored photo, not an in-memory guess -
    // it must survive a page reload (a fresh ReadingsService instance), which
    // this test's isolated TestBed setup already exercises.
    expect(result?.find((r) => r.month === 3)?.evidenceFileName).toBe('medidor.jpg');
    expect(result?.find((r) => r.month === 1)?.counter).toBeNull();
    expect(result?.find((r) => r.month === 1)?.fee).toBeNull();
    expect(result?.find((r) => r.month === 1)?.evidenceFileName).toBeNull();
  });

  it('getReadings returns only anchor-month periods for a utility with an active billing cycle, labeled with both months', () => {
    let result: { month: number; year: number; periodLabel?: string }[] | undefined;

    service.getReadings(1, 'Agua', 2026).subscribe((rows) => (result = rows));

    httpMock.expectOne(UTILITIES_URL).flush([{ id: 1, name: 'Agua' }]);
    httpMock
      .expectOne((r) => r.url === BILLING_PERIODS_URL)
      .flush({
        utilityId: 1,
        periods: [
          {
            anchorMonth: 9,
            anchorYear: 2026,
            secondMonth: 10,
            secondYear: 2026,
            label: 'Septiembre–Octubre 2026',
          },
          {
            anchorMonth: 11,
            anchorYear: 2026,
            secondMonth: 12,
            secondYear: 2026,
            label: 'Noviembre–Diciembre 2026',
          },
        ],
      });
    httpMock.expectOne(DATES_URL).flush([
      { id: 9, month: 'Septiembre', year: '2026' },
      { id: 11, month: 'Noviembre', year: '2026' },
    ]);
    httpMock.expectOne(COUNTER_UTILITIES_URL).flush([]);

    expect(result?.length).toBe(2);
    expect(result?.map((r) => r.month)).toEqual([9, 11]);
    expect(result?.find((r) => r.month === 9)?.periodLabel).toBe('Septiembre–Octubre 2026');
  });

  it('recordReading creates a new CounterUtility with underscore-keyed body when none exists, resolving the new id after a refetch', () => {
    let result: number | undefined;
    service.recordReading(1, 'Agua', 3, 2026, '1520').subscribe((id) => (result = id));

    httpMock.expectOne(UTILITIES_URL).flush([{ id: 1, name: 'Agua' }]);
    httpMock.expectOne(DATES_URL).flush(FULL_YEAR_DATES);
    httpMock
      .expectOne(INVOICES_URL)
      .flush([{ id: 5, totalCounter: '', total: '', dateId: 3, utilityId: 1 }]);
    httpMock.expectOne(COUNTER_UTILITIES_URL).flush([]);

    const postReq = httpMock.expectOne(COUNTER_UTILITIES_URL);
    expect(postReq.request.method).toBe('POST');
    expect(postReq.request.body).toEqual({
      Apartment_Id: 1,
      Date_Id: 3,
      Utility_Id: 1,
      Invoice_Id: 5,
      Counter: '1520',
      Difference: '0',
      Fee: '0',
    });
    // POST's response body echoes the request, not the server-assigned id -
    // recordReading refetches to find it, same as UtilitiesService.getOrCreateUtility.
    postReq.flush({ id: 0 });
    httpMock.expectOne(COUNTER_UTILITIES_URL).flush([
      {
        id: 42,
        apartmentId: 1,
        utilityId: 1,
        dateId: 3,
        invoiceId: 5,
        counter: '1520',
        difference: '0',
        fee: '0',
      },
    ]);

    expect(result).toBe(42);
  });

  it('recordReading updates the existing CounterUtility (PUT) when one already exists, resolving its id', () => {
    let result: number | undefined;
    service.recordReading(1, 'Agua', 3, 2026, '1600').subscribe((id) => (result = id));

    httpMock.expectOne(UTILITIES_URL).flush([{ id: 1, name: 'Agua' }]);
    httpMock.expectOne(DATES_URL).flush(FULL_YEAR_DATES);
    httpMock
      .expectOne(INVOICES_URL)
      .flush([{ id: 5, totalCounter: '', total: '', dateId: 3, utilityId: 1 }]);
    const existing: CounterUtilityDto[] = [
      {
        id: 9,
        apartmentId: 1,
        utilityId: 1,
        dateId: 3,
        invoiceId: 5,
        counter: '1520',
        difference: '15',
        fee: '12500',
      },
    ];
    httpMock.expectOne(COUNTER_UTILITIES_URL).flush(existing);

    const putReq = httpMock.expectOne(`${environment.apiUrl}/CounterUtility/9`);
    expect(putReq.request.method).toBe('PUT');
    expect(putReq.request.body).toEqual({
      Apartment_Id: 1,
      Date_Id: 3,
      Utility_Id: 1,
      Invoice_Id: 5,
      Counter: '1600',
      Difference: '15',
      Fee: '12500',
    });
    putReq.flush({});

    expect(result).toBe(9);
  });

  it('ocrPreviewCounter POSTs the file as FormData and returns the suggestion', () => {
    let result: { suggestedCounter: string | null } | undefined;
    const file = new File(['x'], 'meter.jpg', { type: 'image/jpeg' });

    service.ocrPreviewCounter(file).subscribe((r) => (result = r));

    const req = httpMock.expectOne(`${environment.apiUrl}/CounterUtilities/OcrPreview`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body instanceof FormData).toBe(true);
    req.flush({ suggestedCounter: '1523' });

    expect(result?.suggestedCounter).toBe('1523');
  });

  it('uploadCounterUtilityPhoto POSTs the file as FormData to the CounterUtility photo endpoint', () => {
    let done = false;
    const file = new File(['x'], 'meter.jpg', { type: 'image/jpeg' });

    service.uploadCounterUtilityPhoto(42, file).subscribe(() => (done = true));

    const req = httpMock.expectOne(`${environment.apiUrl}/CounterUtility/42/Photo`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body instanceof FormData).toBe(true);
    req.flush(null);

    expect(done).toBe(true);
  });

  it("getTotalDifference sums every apartment's Difference for a given Utility+Date, ignoring other periods", () => {
    let result: number | undefined;
    service.getTotalDifference(1, 3).subscribe((total) => (result = total));

    const counterUtilities: CounterUtilityDto[] = [
      {
        id: 1,
        apartmentId: 1,
        utilityId: 1,
        dateId: 3,
        invoiceId: 5,
        counter: '1520',
        difference: '11829',
        fee: '437590',
      },
      {
        id: 2,
        apartmentId: 2,
        utilityId: 1,
        dateId: 3,
        invoiceId: 5,
        counter: '900',
        difference: '500',
        fee: '0',
      },
      {
        id: 3,
        apartmentId: 1,
        utilityId: 1,
        dateId: 4,
        invoiceId: 6,
        counter: '1600',
        difference: '80',
        fee: '0',
      }, // different Date_Id
      {
        id: 4,
        apartmentId: 1,
        utilityId: 2,
        dateId: 3,
        invoiceId: 7,
        counter: '200',
        difference: '20',
        fee: '0',
      }, // different Utility_Id
    ];
    httpMock.expectOne(COUNTER_UTILITIES_URL).flush(counterUtilities);

    expect(result).toBe(12329);
  });

  it('getTotalDifference treats a non-numeric or missing Difference as 0', () => {
    let result: number | undefined;
    service.getTotalDifference(1, 3).subscribe((total) => (result = total));

    const counterUtilities: CounterUtilityDto[] = [
      {
        id: 1,
        apartmentId: 1,
        utilityId: 1,
        dateId: 3,
        invoiceId: 5,
        counter: '1520',
        difference: '',
        fee: '0',
      },
      {
        id: 2,
        apartmentId: 2,
        utilityId: 1,
        dateId: 3,
        invoiceId: 5,
        counter: '900',
        difference: '250',
        fee: '0',
      },
    ];
    httpMock.expectOne(COUNTER_UTILITIES_URL).flush(counterUtilities);

    expect(result).toBe(250);
  });

  it('clearCache forces the next getReadings call to refetch CounterUtilities instead of replaying stale data', () => {
    service.getReadings(1, 'Agua', 2026).subscribe();
    httpMock.expectOne(UTILITIES_URL).flush([{ id: 1, name: 'Agua' }]);
    flushDefaultBillingPeriods(httpMock);
    httpMock.expectOne(DATES_URL).flush(FULL_YEAR_DATES);
    httpMock.expectOne(COUNTER_UTILITIES_URL).flush([]);

    service.clearCache();

    let result: { month: number; counter: string | null }[] | undefined;
    service.getReadings(1, 'Agua', 2026).subscribe((rows) => (result = rows));

    // Utilities/Dates/BillingPeriods are unaffected by clearCache (only
    // counterUtilitiesCache$ is invalidated) - already cached from the first
    // getReadings call above.
    httpMock.expectOne(COUNTER_UTILITIES_URL).flush([
      {
        id: 1,
        apartmentId: 1,
        utilityId: 1,
        dateId: 3,
        invoiceId: 1,
        counter: '1520',
        difference: '15',
        fee: '12500',
      },
    ]);

    expect(result?.find((r) => r.month === 3)?.counter).toBe('1520');
  });
});
