import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { ComponentBaseService } from '../../shared/services/component-base.service';
import { catchError, map, Observable, throwError as observableThrowError } from 'rxjs';
import { GraniteNetMappingModel, IDIAGraniteNetMapping, SaveDetails } from './dia-mapping-model';

@Injectable()
export class DiaMappingService extends ComponentBaseService {

  constructor(private _http: HttpClient) { super(); }

  private handleError(res: HttpErrorResponse | any) {
    console.error(res.error || res.body.error);
    return observableThrowError(res.error || 'Server error');
  }

  getDIAGraniteNetworkMappingList(): Observable<IDIAGraniteNetMapping[]> {
    const url = "/api/connectBaseMapping/getDIAMapping";

    return this._http.get<IDIAGraniteNetMapping[]>(url, {}).pipe(map(data => data), catchError(this.handleError));
  }

  saveDIAGraniteNetworkMapping(saveDetails: GraniteNetMappingModel): Observable<SaveDetails> {
    const headers = new HttpHeaders({ 'Content-Type': 'application/json' });

    return this._http
      .post<SaveDetails>('/api/connectBaseMapping/updateDIANetworkMapping/', saveDetails, { headers })
      .pipe(catchError(this.handleError));
  }
}
