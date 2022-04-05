import { Pipe, PipeTransform } from '@angular/core';

@Pipe({name: 'zeroToNa'})
export class ZeroToNaPipe implements PipeTransform {
  constructor() {}
 
  transform(num: number): number | string {
    return !num? 'n/a': num;
  }
}
