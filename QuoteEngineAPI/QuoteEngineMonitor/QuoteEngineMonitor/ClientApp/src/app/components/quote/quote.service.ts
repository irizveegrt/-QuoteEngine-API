import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { catchError, map } from 'rxjs/operators';
import { Observable, throwError as observableThrowError } from 'rxjs';

import { ComponentBaseService } from '../../shared/services/component-base.service';
import { BaseDto } from '../../shared/models/baseDto';

import { KeyValuePair } from '../../shared/models/keyValuePair';
import { environment } from '.././../../environments/environment';
import { IQuoteRequest } from './models/quote-model';

@Injectable()
export class QuoteService extends ComponentBaseService {

  private quoteCache$!: Observable<IQuoteRequest[]>;

  constructor(private _http: HttpClient) { super(); }

  getQuotes(startDate?: Date, endDate?: Date): Observable<IQuoteRequest[]> {
    const url = "/api/quote/getquotes?startDate="+ (startDate? startDate?.toDateString(): "") +
                                     "&endDate="+  (endDate?   endDate?.toDateString(): "");

    return this._http.post<IQuoteRequest[]>(url, {}).pipe(map(data => data), catchError(this.handleError) );
  }

  getAllQuoteStatusList(statusTypeFilter: string): Observable<KeyValuePair<number, string>[]> {
    const url = "/api/quote/getallquotestatuslist?statusTypeFilter="+ (statusTypeFilter? statusTypeFilter: null);

    return this._http.post<KeyValuePair<number, string>[]>(url, {}).pipe(map(data => data), catchError(this.handleError) );
  }

  private handleError(res: HttpErrorResponse | any) {
    console.error(res.error || res.body.error);
    return observableThrowError(res.error || 'Server error');
  }
}
