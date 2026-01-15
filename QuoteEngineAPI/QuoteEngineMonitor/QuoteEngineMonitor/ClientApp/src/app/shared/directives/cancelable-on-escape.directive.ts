import { Directive, HostListener } from '@angular/core';

import { EditableComponent } from '../components/editable/editable.component';

@Directive({
    selector: '[cancelableOnEscape]',
    standalone: false
})
export class CancelableOnEscapeDirective {

  constructor(private editable: EditableComponent) { }

  @HostListener('keyup.escape')
  onEscape() { this.editable.toViewMode(false); }
}
