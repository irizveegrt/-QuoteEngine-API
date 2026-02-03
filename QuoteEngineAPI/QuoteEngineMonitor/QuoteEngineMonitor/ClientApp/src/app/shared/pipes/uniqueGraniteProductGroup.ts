import { Pipe, PipeTransform } from '@angular/core';
import * as _ from 'lodash';

@Pipe({
    name: 'uniqueGraniteProductGroup',
    pure: false,
    standalone: false
})

export class UniqueGraniteProductGroup implements PipeTransform {
  transform(value: any): any {
    if (value !== undefined && value !== null) {
      return _.uniqBy(value, 'graniteProductGroup');
    }
    return value;
  }
}
