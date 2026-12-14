import { Component, Signal, computed } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { BehaviorSubject, EMPTY, catchError, map, switchMap } from 'rxjs';
import { ActiveNotificationsService } from './active-notifications.service';
import { NotificationStatus, ServicePayment } from './notification.model';
import { monthName } from './month-names';
import { LoadState, shownData, toLoadState } from '../shared/load-state';
import { EmptyStateComponent } from '../shared/empty-state/empty-state.component';
import { LoadingIndicatorComponent } from '../shared/loading-indicator/loading-indicator.component';
import { StatusChipComponent } from '../shared/status-chip/status-chip.component';
import { PageHeaderComponent } from '../shared/page-header/page-header.component';

type ActiveNotification = ServicePayment & {
  status: NotificationStatus;
  month: number;
  year: number;
};

interface PeriodGroup {
  month: number;
  year: number;
  monthLabel: string;
  items: ActiveNotification[];
}

interface ApartmentGroup {
  apartment: string;
  owner: string;
  periods: PeriodGroup[];
  worstStatus: NotificationStatus;
}

// Most urgent first - the badge shown at the top of each apartment card is
// the single most urgent status among that apartment's active items, so a
// "Vencido" item elsewhere in the card is never masked by a calmer "Pagado"
// or "No vence aún" row sitting above it.
const STATUS_SEVERITY: Record<NotificationStatus, number> = {
  overdue: 0,
  'due-today': 1,
  'due-soon': 2,
  'not-due': 3,
  paid: 4,
};

@Component({
  selector: 'app-notifications',
  standalone: true,
  imports: [
    CommonModule,
    DatePipe,
    MatCardModule,
    MatTableModule,
    EmptyStateComponent,
    LoadingIndicatorComponent,
    StatusChipComponent,
    PageHeaderComponent,
  ],
  templateUrl: './notifications.component.html',
  styleUrl: './notifications.component.css',
})
export class NotificationsComponent {
  displayedColumns: string[] = ['service', 'dueDate', 'status'];

  // 034-ui-flow-polish US1: loading / ready / error (shared/load-state.ts); "Reintentar" re-runs the load through
  // reload$. A 401 is left to the auth interceptor (it signs out), so the stream just ends quietly then.
  private readonly reload$ = new BehaviorSubject<void>(undefined);
  readonly state: Signal<LoadState<ApartmentGroup[]>>;
  readonly groups = computed(() => shownData(this.state()) ?? []);

  constructor(private activeNotificationsService: ActiveNotificationsService) {
    this.state = toSignal(
      this.reload$.pipe(
        switchMap(() =>
          this.activeNotificationsService.getActiveNotifications().pipe(
            map((notifications) => this.groupByApartmentAndPeriod(notifications)),
            toLoadState<ApartmentGroup[]>(),
            catchError(() => EMPTY),
          ),
        ),
      ),
      { initialValue: { status: 'loading' } as LoadState<ApartmentGroup[]> },
    );
  }

  /** "Reintentar": ignored while a request runs (FR-007). */
  retry(): void {
    if (this.state().status === 'loading') {
      return;
    }
    this.reload$.next();
  }

  private readonly notificationCount = computed(() =>
    this.groups().reduce((sum, g) => sum + g.periods.reduce((s, p) => s + p.items.length, 0), 0),
  );
  private readonly apartmentCount = computed(() => this.groups().length);

  readonly hint = computed(() => {
    const notifications = this.notificationCount();
    const apartments = this.apartmentCount();
    return `${notifications} aviso${notifications === 1 ? '' : 's'} activo${notifications === 1 ? '' : 's'} en ${apartments} apartamento${apartments === 1 ? '' : 's'}.`;
  });

  private groupByApartmentAndPeriod(notifications: ActiveNotification[]): ApartmentGroup[] {
    const byApartment = new Map<string, ApartmentGroup>();

    for (const notification of notifications) {
      let apartmentGroup = byApartment.get(notification.apartment);
      if (!apartmentGroup) {
        apartmentGroup = {
          apartment: notification.apartment,
          owner: notification.owner,
          periods: [],
          worstStatus: notification.status,
        };
        byApartment.set(notification.apartment, apartmentGroup);
      } else if (
        STATUS_SEVERITY[notification.status] < STATUS_SEVERITY[apartmentGroup.worstStatus]
      ) {
        apartmentGroup.worstStatus = notification.status;
      }

      let periodGroup = apartmentGroup.periods.find(
        (p) => p.month === notification.month && p.year === notification.year,
      );
      if (!periodGroup) {
        periodGroup = {
          month: notification.month,
          year: notification.year,
          monthLabel: monthName(notification.month),
          items: [],
        };
        apartmentGroup.periods.push(periodGroup);
      }

      periodGroup.items.push(notification);
    }

    return Array.from(byApartment.values());
  }
}
