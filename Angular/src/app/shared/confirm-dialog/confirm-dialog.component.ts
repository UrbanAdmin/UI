import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';

/** 034-ui-flow-polish US2 (FR-018): what the in-app confirmation asks. */
export interface ConfirmRequest {
  title: string;
  message: string;
  confirmLabel: string;
  cancelLabel: string;
}

/**
 * The app's own confirmation, used for logout and deletes instead of window.confirm. It closes with
 * true only from the confirm button; Cancelar closes with false, and Escape or a click outside close
 * with undefined (read as "no" by confirmAction).
 */
@Component({
  selector: 'app-confirm-dialog',
  standalone: true,
  imports: [MatDialogModule, MatButtonModule],
  templateUrl: './confirm-dialog.component.html',
  styleUrl: './confirm-dialog.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ConfirmDialogComponent {
  readonly data = inject<ConfirmRequest>(MAT_DIALOG_DATA);
}
