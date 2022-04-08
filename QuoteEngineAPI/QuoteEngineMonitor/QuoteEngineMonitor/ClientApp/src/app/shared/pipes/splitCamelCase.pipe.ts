import { Pipe, PipeTransform } from '@angular/core';

@Pipe({name: 'splitCamelCase'})
export class SplitCamelCase implements PipeTransform {
  constructor() {}
 
  transform(s: string):  string {
    return s.replace(/([a-z])([A-Z])/g, '$1 $2');
  }
}
