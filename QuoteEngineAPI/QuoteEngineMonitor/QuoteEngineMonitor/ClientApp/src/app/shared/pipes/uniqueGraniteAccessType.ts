import { Pipe, PipeTransform } from '@angular/core';
import * as _ from 'lodash';

@Pipe({
    name: 'uniqueGraniteAccessType',
    pure: false,
    standalone: false
})

export class UniqueGraniteAccessType implements PipeTransform {
  transform(value: any): any {
    if (value !== undefined && value !== null) {
      return _.uniqBy(value, 'graniteAccessType');
    }
    return value;
  }
}
