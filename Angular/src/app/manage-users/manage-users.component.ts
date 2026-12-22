import {
  Component,
  ChangeDetectionStrategy,
  DestroyRef,
  NgZone,
  computed,
  inject,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatDialog } from '@angular/material/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { Subscription } from 'rxjs';

import { Apartment } from '../shared/apartment.model';
import { ApartmentsService } from '../shared/apartments.service';
import { User } from '../shared/user.model';
import { UsersService } from '../shared/users.service';
import { UserDialogComponent } from '../user-dialog/user-dialog.component';
import { LoadState, shownData, toLoadState } from '../shared/load-state';
import { EmptyStateComponent } from '../shared/empty-state/empty-state.component';
import { LoadingIndicatorComponent } from '../shared/loading-indicator/loading-indicator.component';
import { PageHeaderComponent } from '../shared/page-header/page-header.component';
import { ListSearchComponent } from '../shared/list-search/list-search.component';
import { USER_FILTERS, EMPTY_QUERY, ListQuery, filterUsers } from '../shared/list-query';
import { confirmAction, deleteRequest } from '../shared/confirm-dialog/confirm';

@Component({
  selector: 'app-manage-users',
  standalone: true,
  templateUrl: './manage-users.component.html',
  styleUrl: './manage-users.component.css',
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
export class ManageUsersComponent {
  private readonly usersService = inject(UsersService);
  private readonly apartmentsService = inject(ApartmentsService);
  private readonly dialog = inject(MatDialog);
  private readonly ngZone = inject(NgZone);
  readonly displayedColumns: string[] = ['username', 'role', 'apartment', 'actions'];
  readonly deleteError = signal<string | null>(null);

  // 034-ui-flow-polish US1: loading / ready / error in one signal (shared/load-state.ts). A reload after a
  // create/edit/delete keeps the table and flags refreshFailed when it fails (FR-006).
  readonly state = signal<LoadState<User[]>>({ status: 'loading' });
  readonly users = computed(() => shownData(this.state()) ?? []);

  // 034-ui-flow-polish US3 (FR-019..FR-025): the query lives apart from the loaded data, so it stays applied after a reload.
  readonly filters = USER_FILTERS;
  readonly query = signal<ListQuery>(EMPTY_QUERY);
  readonly result = computed(() => filterUsers(this.users(), this.apartments(), this.query()));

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

  private load(previous?: User[]): void {
    this.loadSubscription?.unsubscribe();
    this.loadSubscription = this.usersService
      .getUsers()
      .pipe(toLoadState(previous))
      // A 401 is rethrown by toLoadState: the auth interceptor already signs the user out.
      .subscribe({ next: (state) => this.state.set(state), error: () => undefined });
  }

  private readonly apartments = toSignal(this.apartmentsService.getApartments(), {
    initialValue: [] as Apartment[],
  });

  roleLabel(role: string): string {
    return role === 'Admin' ? 'Administrador' : 'Arrendatario';
  }

  apartmentNumber(apartmentId: number | null): string {
    if (apartmentId === null) {
      return '—';
    }
    return this.apartments().find((a) => a.id === apartmentId)?.number ?? '—';
  }

  openCreateDialog(): void {
    this.dialog
      .open(UserDialogComponent, { width: '420px', data: { user: null } })
      .afterClosed()
      .subscribe((saved) => {
        // MatDialog emits afterClosed() from outside NgZone (its close
        // animation runs via runOutsideAngular), so reassigning users$
        // here needs to explicitly re-enter the zone - otherwise no change
        // detection ever runs and the async pipe never re-subscribes,
        // silently skipping the refetch.
        if (saved) {
          this.ngZone.run(() => this.refresh());
        }
      });
  }

  openEditDialog(user: User): void {
    this.dialog
      .open(UserDialogComponent, { width: '420px', data: { user } })
      .afterClosed()
      .subscribe((saved) => {
        // MatDialog emits afterClosed() from outside NgZone (its close
        // animation runs via runOutsideAngular), so reassigning users$
        // here needs to explicitly re-enter the zone - otherwise no change
        // detection ever runs and the async pipe never re-subscribes,
        // silently skipping the refetch.
        if (saved) {
          this.ngZone.run(() => this.refresh());
        }
      });
  }

  /** 034-ui-flow-polish US2 (FR-018): the in-app confirmation, not window.confirm. */
  deleteUser(user: User): void {
    confirmAction(this.dialog, deleteRequest(`¿Eliminar el usuario ${user.username}?`)).subscribe(
      (confirmed) => {
        if (!confirmed) {
          return;
        }
        // afterClosed() emits outside NgZone (see openCreateDialog).
        this.ngZone.run(() => {
          this.deleteError.set(null);
          this.usersService.deleteUser(user.id).subscribe({
            next: () => this.refresh(),
            error: (err: HttpErrorResponse) =>
              this.deleteError.set(
                typeof err.error === 'string' ? err.error : 'No se pudo eliminar el usuario',
              ),
          });
        });
      },
    );
  }

  private refresh(): void {
    this.load(shownData(this.state()));
  }
}
