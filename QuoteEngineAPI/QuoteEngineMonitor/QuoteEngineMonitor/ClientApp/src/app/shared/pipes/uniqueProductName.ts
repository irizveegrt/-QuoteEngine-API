import { Pipe, PipeTransform } from '@angular/core';
import * as _ from 'lodash';

@Pipe({
    name: 'uniqueProductName',
    pure: false,
    standalone: false
})

export class UniqueProductName implements PipeTransform {
  transform(value: any): any {
    if (value !== undefined && value !== null) {
      return _.uniqBy(value, 'connectBaseProductName');
    }
    return value;
  }
}
