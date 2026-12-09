import { ComponentFixture, TestBed } from '@angular/core/testing';

import { EmptyStateComponent } from './empty-state.component';

describe('EmptyStateComponent', () => {
  let fixture: ComponentFixture<EmptyStateComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EmptyStateComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(EmptyStateComponent);
  });

  it('renders the icon and message', () => {
    fixture.componentRef.setInput('icon', 'inbox');
    fixture.componentRef.setInput('message', 'No hay nada aquí todavía.');
    fixture.detectChanges();

    const el: HTMLElement = fixture.nativeElement;
    expect(el.querySelector('mat-icon')?.textContent?.trim()).toBe('inbox');
    expect(el.textContent).toContain('No hay nada aquí todavía.');
  });

  it('does not render an action button when actionLabel is not set', () => {
    fixture.componentRef.setInput('icon', 'inbox');
    fixture.componentRef.setInput('message', 'No hay nada aquí todavía.');
    fixture.detectChanges();

    const el: HTMLElement = fixture.nativeElement;
    expect(el.querySelector('button')).toBeNull();
  });

  it('renders an action button when actionLabel is set, and emits action on click', () => {
    fixture.componentRef.setInput('icon', 'inbox');
    fixture.componentRef.setInput('message', 'No hay nada aquí todavía.');
    fixture.componentRef.setInput('actionLabel', 'Agregar usuario');
    fixture.detectChanges();

    const emitted: void[] = [];
    fixture.componentInstance.action.subscribe(() => emitted.push(undefined));

    const el: HTMLElement = fixture.nativeElement;
    const button = el.querySelector('button') as HTMLButtonElement;
    expect(button).not.toBeNull();
    expect(button.textContent).toContain('Agregar usuario');

    button.click();
    expect(emitted.length).toBe(1);
  });

  // 034-ui-flow-polish US1: the same component shows a load failure with "Reintentar".
  it('with tone="error" is announced as an alert and uses the error look', () => {
    fixture.componentRef.setInput('icon', 'cloud_off');
    fixture.componentRef.setInput('message', 'No se pudieron cargar los apartamentos.');
    fixture.componentRef.setInput('tone', 'error');
    fixture.componentRef.setInput('actionLabel', 'Reintentar');
    fixture.detectChanges();

    const box = (fixture.nativeElement as HTMLElement).querySelector('.empty-state') as HTMLElement;
    expect(box.getAttribute('role')).toBe('alert');
    expect(box.classList).toContain('empty-state--error');

    const emitted: void[] = [];
    fixture.componentInstance.action.subscribe(() => emitted.push(undefined));
    (box.querySelector('button') as HTMLButtonElement).click();
    expect(emitted.length).toBe(1);
  });

  it('by default has neither the alert role nor the error look', () => {
    fixture.componentRef.setInput('icon', 'inbox');
    fixture.componentRef.setInput('message', 'No hay nada aquí todavía.');
    fixture.detectChanges();

    const box = (fixture.nativeElement as HTMLElement).querySelector('.empty-state') as HTMLElement;
    expect(box.getAttribute('role')).toBeNull();
    expect(box.classList).not.toContain('empty-state--error');
  });
});
