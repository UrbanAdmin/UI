import { Component, ChangeDetectionStrategy, input, model } from '@angular/core';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';

/** 034-ui-flow-polish US3 (FR-019..FR-022): the search box, the filter choices and "N de M" of an admin list. */
@Component({
  selector: 'app-list-search',
  standalone: true,
  imports: [MatButtonToggleModule, MatFormFieldModule, MatIconModule, MatInputModule],
  templateUrl: './list-search.component.html',
  styleUrl: './list-search.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListSearchComponent {
  readonly label = input.required<string>();
  readonly placeholder = input.required<string>();
  readonly filters = input.required<readonly string[]>();
  readonly countLabel = input('');
  readonly search = model.required<string>();
  readonly filter = model.required<string>();
}
