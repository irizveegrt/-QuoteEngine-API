import { Directive, HostListener } from '@angular/core';

import { EditableComponent } from '../components/editable/editable.component';

@Directive({
    selector: '[updateableOnEnter]',
    standalone: false
})
export class UpdateableOnEnterDirective {

  constructor(private editable: EditableComponent) { }

  @HostListener('keyup.enter')
  onEnter() { this.editable.toViewMode(true); }
}
