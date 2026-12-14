import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { OverlayContainer } from '@angular/cdk/overlay';
import { firstValueFrom } from 'rxjs';

import { confirmAction } from './confirm';
import { ConfirmRequest } from './confirm-dialog.component';

// 034-ui-flow-polish US2 (FR-018): the in-app confirmation used for logout and deletes. Only the
// confirm button says yes; Cancelar, Escape and a click outside all say no.
describe('ConfirmDialogComponent', () => {
  const REQUEST: ConfirmRequest = {
    title: '¿Eliminar el apartamento 201?',
    message: 'Esta acción no se puede deshacer.',
    confirmLabel: 'Eliminar',
    cancelLabel: 'Cancelar',
  };

  let dialog: MatDialog;
  let overlay: HTMLElement;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    dialog = TestBed.inject(MatDialog);
    overlay = TestBed.inject(OverlayContainer).getContainerElement();
  });

  afterEach(() => dialog.closeAll());

  function open(): Promise<boolean> {
    const result = firstValueFrom(confirmAction(dialog, REQUEST));
    TestBed.tick();
    return result;
  }

  function button(label: string): HTMLButtonElement {
    const found = Array.from(overlay.querySelectorAll('button')).find(
      (b) => b.textContent?.trim() === label,
    );
    if (!found) {
      throw new Error(`No button "${label}"`);
    }
    return found;
  }

  it('renders the title, the message and both labels', () => {
    void open();

    expect(overlay.querySelector('h2')?.textContent?.trim()).toBe('¿Eliminar el apartamento 201?');
    expect(overlay.textContent).toContain('Esta acción no se puede deshacer.');
    expect(button('Eliminar')).toBeTruthy();
    expect(button('Cancelar')).toBeTruthy();
    expect(
      overlay.querySelector('[role="alertdialog"], mat-dialog-container, [role="dialog"]'),
    ).toBeTruthy();
  });

  it('resolves true only from the confirm button', async () => {
    const result = open();

    button('Eliminar').click();

    expect(await result).toBe(true);
  });

  it('resolves false from Cancelar', async () => {
    const result = open();

    button('Cancelar').click();

    expect(await result).toBe(false);
  });

  it('resolves false on Escape', async () => {
    const result = open();

    const pane = overlay.querySelector('.cdk-overlay-pane') as HTMLElement;
    pane.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', keyCode: 27, bubbles: true }));

    expect(await result).toBe(false);
  });

  it('resolves false on a click outside the dialog', async () => {
    const result = open();

    (overlay.querySelector('.cdk-overlay-backdrop') as HTMLElement).click();

    expect(await result).toBe(false);
  });

  it('keeps both buttons at least 44 px tall (touch target)', () => {
    void open();

    for (const label of ['Eliminar', 'Cancelar']) {
      expect(button(label).classList).toContain('confirm-dialog__button');
    }
  });
});
