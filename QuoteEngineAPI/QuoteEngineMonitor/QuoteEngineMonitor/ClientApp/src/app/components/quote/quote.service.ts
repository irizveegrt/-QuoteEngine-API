import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { catchError, map } from 'rxjs/operators';
import { Observable, throwError as observableThrowError } from 'rxjs';

import { ComponentBaseService } from '../../shared/services/component-base.service';
import { BaseDto } from '../../shared/models/baseDto';

import { LookupItem } from '../../shared/models/lookupItem';
import { EntityHistoryDto } from '../../shared/models/entityHistoryDto';
import { QuoteDto } from './models/quoteDto';

@Injectable()
export class QuoteService extends ComponentBaseService {

  private quoteCache$!: Observable<QuoteDto[]>;

  constructor(private _http: HttpClient) { super(); }

  getQuotes(): Observable<QuoteDto[]> {
    return this._http.post<QuoteDto[]>("/api/quote/getquotes", {}).pipe(map(data => data), catchError(this.handleError) );
  }

  private handleError(res: HttpErrorResponse | any) {
    console.error(res.error || res.body.error);
    return observableThrowError(res.error || 'Server error');
  }
}
