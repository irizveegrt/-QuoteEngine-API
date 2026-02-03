import { Pipe, PipeTransform } from '@angular/core';

@Pipe({
    name: 'nullDate',
    standalone: false
})
export class NullDatePipe implements PipeTransform {
  constructor() {}
 
  transform(date: string): string | null {
    return date === null || date === "1900-01-01T00:00:00"|| date === "0001-01-01T00:00:00"? null: date;
  }
}
