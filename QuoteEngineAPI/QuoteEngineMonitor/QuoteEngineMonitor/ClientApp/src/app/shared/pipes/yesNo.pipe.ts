import { Pipe, PipeTransform } from '@angular/core';

@Pipe({name: 'yesNo'})
export class YesNoPipe implements PipeTransform {
  constructor() {}
 
  transform(bool: boolean): number | string {
    return bool? 'Yes': 'No';
  }
}
