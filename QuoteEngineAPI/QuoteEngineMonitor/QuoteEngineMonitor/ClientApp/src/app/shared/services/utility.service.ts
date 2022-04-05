
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { of, forkJoin, Observable, Subject } from 'rxjs';
import { catchError, shareReplay, publishReplay, refCount, map } from 'rxjs/operators';

import { User } from '../models/user';
import { ComponentBaseService } from './component-base.service';

@Injectable()
export class UtilityService {
  public leftPad(val:number, resultLength = 2, leftpadChar = '0'): string {  return (String(leftpadChar).repeat(resultLength) + String(val)).slice(String(val).length); }

  public normalizeValue(value: string): string { return value? value.toLowerCase().replace(/\s/g, ''): ""; }

  public splitCamelCase(s: string) { return s.replace(/([a-z])([A-Z])/g, '$1 $2'); }

  public isValidDate(date: string) { return date && date !== "1900-01-01T00:00:00" && date !== "0001-01-01T00:00:00"; }

  public dateAsYYYYMMDDTHHNNSS(dateStr:string): string {
    const date = new Date(dateStr);
    return date.getFullYear()
            + '-' + this.leftPad(date.getMonth() + 1, 2)
            + '-' + this.leftPad(date.getDate(), 2)
            + 'T' + this.leftPad(date.getHours(), 2)
            + ':' + this.leftPad(date.getMinutes(), 2)
            + ':' + this.leftPad(date.getSeconds(), 2);
  }

  keyPressAlphaNumeric(event: any) {

    const key = String.fromCharCode(event.keyCode);

    if (/[a-zA-Z0-9]/.test(key)) {
      return true;
    }
    else {
      event.preventDefault(); return false;
    }
  }

  stringify(o: object) { return JSON.stringify(o); }
}
