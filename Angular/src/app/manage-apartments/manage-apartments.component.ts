import {
  Component,
  ChangeDetectionStrategy,
  DestroyRef,
  NgZone,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatDialog } from '@angular/material/dialog';
import { Subscription } from 'rxjs';

import { Apartment } from '../shared/apartment.model';
import { ApartmentsService } from '../shared/apartments.service';
import { ApartmentDialogComponent } from '../apartment-dialog/apartment-dialog.component';
import { LoadState, shownData, toLoadState } from '../shared/load-state';
import { EmptyStateComponent } from '../shared/empty-state/empty-state.component';
import { LoadingIndicatorComponent } from '../shared/loading-indicator/loading-indicator.component';
import { PageHeaderComponent } from '../shared/page-header/page-header.component';
import { ListSearchComponent } from '../shared/list-search/list-search.component';
import { APARTMENT_FILTERS, EMPTY_QUERY, ListQuery, filterApartments } from '../shared/list-query';
import { confirmAction, deleteRequest } from '../shared/confirm-dialog/confirm';

@Component({
  selector: 'app-manage-apartments',
  standalone: true,
  templateUrl: './manage-apartments.component.html',
  styleUrl: './manage-apartments.component.css',
  changeDetection: ChangeDetectionStrategy.Eager,
  imports: [
    CommonModule,
    MatButtonModule,
    MatCardModule,
    MatIconModule,
    MatTableModule,
    EmptyStateComponent,
    LoadingIndicatorComponent,
    PageHeaderComponent,
    ListSearchComponent,
  ],
})
export class ManageApartmentsComponent {
  private readonly apartmentsService = inject(ApartmentsService);
  private readonly dialog = inject(MatDialog);
  private readonly ngZone = inject(NgZone);
  readonly displayedColumns: string[] = [
    'number',
    'owner',
    'status',
    'contractStartDate',
    'contract',
    'actions',
  ];

  // 034-ui-flow-polish US1: loading / ready / error in one signal (shared/load-state.ts). A reload after a
  // create/edit/delete keeps the table and flags refreshFailed when it fails (FR-006).
  readonly state = signal<LoadState<Apartment[]>>({ status: 'loading' });
  readonly apartments = computed(() => shownData(this.state()) ?? []);

  // 034-ui-flow-polish US3 (FR-019..FR-025): the query lives apart from the loaded data, so it stays applied after a reload.
  readonly filters = APARTMENT_FILTERS;
  readonly query = signal<ListQuery>(EMPTY_QUERY);
  readonly result = computed(() => filterApartments(this.apartments(), this.query()));

  setQuery(change: Partial<ListQuery>): void {
    this.query.update((query) => ({ ...query, ...change }));
  }

  clearQuery(): void {
    this.query.set(EMPTY_QUERY);
  }
  readonly refreshFailed = computed(() => {
    const state = this.state();
    return state.status === 'ready' && state.refreshFailed === true;
  });
  private loadSubscription?: Subscription;

  readonly hint = computed(() => {
    if (this.state().status !== 'ready') {
      return '';
    }
    const count = this.apartments().length;
    return `${count} unidad${count === 1 ? '' : 'es'} registrada${count === 1 ? '' : 's'}.`;
  });

  constructor() {
    this.load();
    inject(DestroyRef).onDestroy(() => this.loadSubscription?.unsubscribe());
  }

  /** "Reintentar": ignored while a request runs (FR-007). */
  retry(): void {
    const state = this.state();
    if (state.status === 'loading' || (state.status === 'ready' && state.refreshing)) {
      return;
    }
    this.load();
  }

  private load(previous?: Apartment[]): void {
    this.loadSubscription?.unsubscribe();
    this.loadSubscription = this.apartmentsService
      .getApartments()
      .pipe(toLoadState(previous))
      // A 401 is rethrown by toLoadState: the auth interceptor already signs the user out.
      .subscribe({ next: (state) => this.state.set(state), error: () => undefined });
  }

  viewContract(apartment: Apartment): void {
    this.apartmentsService.downloadContract(apartment.id).subscribe((blob) => {
      const url = URL.createObjectURL(blob);
      // 047 T011 (Snyk Code javascript/OR): open only the blob: URL made from the downloaded file.
      if (url.startsWith('blob:')) {
        window.open(url, '_blank');
      }
    });
  }

  openCreateDialog(): void {
    this.dialog
      .open(ApartmentDialogComponent, { width: '420px', data: { apartment: null } })
      .afterClosed()
      .subscribe((saved) => {
        // MatDialog emits afterClosed() from outside NgZone (its close
        // animation runs via runOutsideAngular), so reassigning apartments$
        // here needs to explicitly re-enter the zone - otherwise no change
        // detection ever runs and the async pipe never re-subscribes,
        // silently skipping the refetch.
        if (saved) {
          this.ngZone.run(() => this.refresh());
        }
      });
  }

  openEditDialog(apartment: Apartment): void {
    const dialogRef = this.dialog.open(ApartmentDialogComponent, {
      width: '420px',
      data: { apartment },
    });
    // 047 T011: "Ver contrato" in the dialog opens this row's contract (the subscription ends with the dialog).
    dialogRef.componentInstance.contractRequested.subscribe(() => this.viewContract(apartment));
    dialogRef.afterClosed().subscribe((saved) => {
      // MatDialog emits afterClosed() from outside NgZone (its close
      // animation runs via runOutsideAngular), so reassigning apartments$
      // here needs to explicitly re-enter the zone - otherwise no change
      // detection ever runs and the async pipe never re-subscribes,
      // silently skipping the refetch.
      if (saved) {
        this.ngZone.run(() => this.refresh());
      }
    });
  }

  /** 034-ui-flow-polish US2 (FR-018): the in-app confirmation, not window.confirm. */
  deleteApartment(apartment: Apartment): void {
    confirmAction(
      this.dialog,
      deleteRequest(`¿Eliminar el apartamento ${apartment.number}?`),
    ).subscribe((confirmed) => {
      if (!confirmed) {
        return;
      }
      // afterClosed() emits outside NgZone (see openCreateDialog).
      this.ngZone.run(() =>
        this.apartmentsService.deleteApartment(apartment.id).subscribe(() => this.refresh()),
      );
    });
  }

  private refresh(): void {
    this.load(shownData(this.state()));
  }
}
