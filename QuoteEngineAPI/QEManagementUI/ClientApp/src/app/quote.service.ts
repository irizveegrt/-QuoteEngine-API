import { Injectable } from '@angular/core';

import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { QuoteRequestUI } from './quote-model';
import {
  catchError,
  map,
  Observable,
  throwError as observableThrowError,
} from 'rxjs';
import { environment } from '../environments/environment';

@Injectable({
  providedIn: 'root',
})
export class QuoteService {
  constructor(private _http: HttpClient) {}

  getQuotes(): Observable<QuoteRequestUI[]> {
    return this._http
      .get<QuoteRequestUI[]>(environment.apiUrl + '/qeapi/quote')
      .pipe(
        map((data) => data),
        catchError(this.handleError)
      );
  }

  private handleError(res: HttpErrorResponse | any) {
    console.error(res.error || res.body.error);
    return observableThrowError(res.error || 'Server error');
  }
}
