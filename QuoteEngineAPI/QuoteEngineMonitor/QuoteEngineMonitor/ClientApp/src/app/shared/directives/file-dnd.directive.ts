import { Directive, Output, EventEmitter, HostBinding, HostListener} from '@angular/core';

@Directive({
    selector: '[fileDnd]',
    standalone: false
})
export class FileDndDirective {
  @HostBinding('class.fileover') isFileIver = false;

  @Output() fileDropped = new EventEmitter<any>();

  @HostListener('dragover', ['$event']) onDragOver(event: DragEvent) {
    this.isFileIver = true; event.preventDefault(); event.stopPropagation();
  }

  @HostListener('dragleave', ['$event']) public onDragLeave(event: DragEvent) {
    this.isFileIver = false; event.preventDefault(); event.stopPropagation();
  }

  @HostListener('drop', ['$event']) public ondrop(event: any) {
    this.isFileIver = false; event.preventDefault();  event.stopPropagation();
    
    const files = event.dataTransfer.files;

    if (files.length > 0) this.fileDropped.emit(files);
  }
}
