
import { Directive, HostListener } from '@angular/core';

import { EditableComponent } from '../components/editable/editable.component';

@Directive({
  selector: '[editableonblur]'
})
export class EditableOnblueDirective {

  constructor(private editable: EditableComponent) { }

  @HostListener("blur", ["$event"])
  onBlur(event:FocusEvent) { this.editable.onBlur(); }
}
