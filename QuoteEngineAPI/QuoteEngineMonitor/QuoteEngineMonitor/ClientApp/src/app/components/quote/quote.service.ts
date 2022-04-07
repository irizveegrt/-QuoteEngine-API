import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { catchError, map } from 'rxjs/operators';
import { Observable, throwError as observableThrowError } from 'rxjs';

import { ComponentBaseService } from '../../shared/services/component-base.service';
import { BaseDto } from '../../shared/models/baseDto';

import { LookupItem } from '../../shared/models/lookupItem';
import { EntityHistoryDto } from '../../shared/models/entityHistoryDto';
import { environment } from '.././../../environments/environment';
import { QuoteDto } from './models/quoteDto';
import { QuoteRequestUI } from './models/quote-model';

@Injectable()
export class QuoteService extends ComponentBaseService {

  private quoteCache$!: Observable<QuoteDto[]>;

  constructor(private _http: HttpClient) { super(); }

  getQuotes(): Observable<QuoteRequestUI[]> {
    return this._http
      .get<QuoteRequestUI[]>(environment.apiUrl + '/qeapi/quote')
      .pipe(
        map((data) => data),
        catchError(this.handleError)
      );
  }
  //getQuotes(): Observable<QuoteDto[]> {
  //  return this._http.post<QuoteDto[]>("/api/quote/getquotes", {}).pipe(map(data => data), catchError(this.handleError) );
  //}

  private handleError(res: HttpErrorResponse | any) {
    console.error(res.error || res.body.error);
    return observableThrowError(res.error || 'Server error');
  }
}
