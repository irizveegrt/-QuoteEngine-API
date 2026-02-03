import { Component, ContentChild, EventEmitter, ElementRef, Input, OnChanges, OnDestroy, Output, SimpleChanges} from '@angular/core';

import { Subject, ReplaySubject } from 'rxjs';

import { EditModeDirective } from '../../directives/edit-mode.directive';
import { ViewModeDirective } from '../../directives/view-mode.directive';

@Component({
    selector: 'editable',
    template: `
    <ng-container *ngTemplateOutlet="currentView"></ng-container>
  `,
    standalone: false
})
export class EditableComponent implements OnDestroy, OnChanges  {
  constructor(private host: ElementRef) {   }

  mode: 'view' | 'edit' = 'view';

  @Input() editable = false;

  @Output() blur = new EventEmitter();
  @Output() editCancel = new EventEmitter();
  @ContentChild(ViewModeDirective) viewModeTpl: ViewModeDirective | null = null;
  @ContentChild(EditModeDirective) editModeTpl: EditModeDirective | null = null;

  editMode = new Subject();
  editMode$ = this.editMode.asObservable();

  private destroyed$: ReplaySubject<boolean> = new ReplaySubject(1);
  ngOnDestroy() { this.destroyed$.next(true); this.destroyed$.complete(); }

  get currentView() {
    return this.mode === 'view' ? this.viewModeTpl?.tpl : this.editModeTpl?.tpl;
  }

  ngOnInit() {
    this.viewModeHandler();
    this.editModeHandler();
  }

  ngOnChanges(changes: SimpleChanges){
   if(changes.editable){
      changes.editable.currentValue === "true"? this.viewModeHandler(): this.editModeHandler();
    }
  }

  private viewModeHandler() { this.mode = 'edit'; }

  private editModeHandler() { this.mode = 'view'; }

  public onBlur() { this.blur.emit(); }

  toViewMode(shoudlUpdate:boolean) { if (shoudlUpdate) this.blur.emit(); else this.editCancel.emit(); this.mode = 'view'; }

  private get element() { return this.host.nativeElement;} 
}
