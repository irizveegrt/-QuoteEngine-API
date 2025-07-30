import { Injectable } from '@angular/core';
import { ComponentBaseService } from '../../shared/services/component-base.service';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { catchError, map, Observable, throwError as observableThrowError } from 'rxjs';
import { IDBCacheRecord } from './models/cache-models';

@Injectable({
  providedIn: 'root'
})
export class CacheManagementService extends ComponentBaseService {

  constructor(private _http: HttpClient) { super(); }

  private handleError(res: HttpErrorResponse | any) {
    console.error(res.error || res.body.error);
    return observableThrowError(res.error || 'Server error');
  }

  getCarrierCache(): Observable<IDBCacheRecord[]> {
    const url = "/api/cache-management/getCache";

    return this._http.get<IDBCacheRecord[]>(url, {}).pipe(map(data => data), catchError(this.handleError));
  }

  clearSelectedAddresses(updates: IDBCacheRecord[]): Observable<boolean> {
    const url = "/api/cache-management/clearSelectedAddresses";

    const headers = new HttpHeaders({ 'Content-Type': 'application/json' });

    return this._http
      .post<boolean>('/api/cache-management/clearSelectedAddresses', updates, { headers })
      .pipe(catchError(this.handleError));
  }
}
