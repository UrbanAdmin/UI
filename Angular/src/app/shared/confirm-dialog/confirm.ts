import { MatDialog } from '@angular/material/dialog';
import { Observable, map } from 'rxjs';

import { ConfirmDialogComponent, ConfirmRequest } from './confirm-dialog.component';

/**
 * 034-ui-flow-polish US2 (FR-018): opens the in-app confirmation and emits true only when the user
 * pressed the confirm button. Focus starts on Cancelar, the safe choice (as in the approved mockup).
 */
export function confirmAction(dialog: MatDialog, request: ConfirmRequest): Observable<boolean> {
  return dialog
    .open(ConfirmDialogComponent, {
      data: request,
      width: '400px',
      maxWidth: 'calc(100vw - 32px)',
      autoFocus: '.confirm-dialog__cancel',
      // The title (mat-dialog-title) labels the dialog.
      role: 'alertdialog',
    })
    .afterClosed()
    .pipe(map((result) => result === true));
}

/** The question asked before a delete (apartments, users). */
export function deleteRequest(title: string): ConfirmRequest {
  return {
    title,
    message: 'Esta acción no se puede deshacer.',
    confirmLabel: 'Eliminar',
    cancelLabel: 'Cancelar',
  };
}

/** The question asked before signing out; the same words as the mobile app. */
export const LOGOUT_REQUEST: ConfirmRequest = {
  title: '¿Cerrar sesión?',
  message: 'Tendrás que ingresar de nuevo para ver tus pagos y avisos.',
  confirmLabel: 'Cerrar sesión',
  cancelLabel: 'Cancelar',
};
