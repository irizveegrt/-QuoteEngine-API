import { HttpParams } from '@angular/common/http';

import { IDictionary } from '../models/dictionary';
import { Cache } from '../models/cache';

import * as moment from 'moment';

export class ComponentBaseService {

  protected _cache: IDictionary<Cache> = {};

  protected ckearCache(key: string) {
    this._cache[key] === undefined
  }

  protected getCache(key: string, expiresInMinutes: number = 240): Cache {
    if ((this._cache[key] === undefined) || (this._cache[key].expiresOn < new Date())) {
      this._cache[key] = new Cache()
      this._cache[key].expiresOn = moment(new Date()).add(expiresInMinutes, 'm').toDate();
    }

    return this._cache[key];
  }

  protected ConvertModelToHttpParams(model: any): HttpParams {

    let params = new HttpParams();

    for (let prop in model) {
      if (model.hasOwnProperty(prop)) {
        let value: any = model[prop];
        if (value instanceof Date) {
          value = value == null ? null : moment.utc(value).format('MM/DD/YYYY');
        }
        params = params.append(prop, value);
      }
    }

    return params;
  }

}
