import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { catchError, map } from 'rxjs/operators';
import { Observable, throwError as observableThrowError } from 'rxjs';
import { ComponentBaseService } from '../../shared/services/component-base.service';
import { IConnectBaseMappingList } from './models/connect-base-mapping-list-model';
import { ConnectBaseMappingEditModel } from './models/connect-base-mapping-edit-model';

@Injectable()
export class ConnectBaseMappingService extends ComponentBaseService {

  constructor(private _http: HttpClient) { super(); }

  private handleError(res: HttpErrorResponse | any) {
    console.error(res.error || res.body.error);
    return observableThrowError(res.error || 'Server error');
  }

  getAllConnectBaseMappingList(): Observable<IConnectBaseMappingList[]> {
    const url = "/api/connectBaseMapping/getConnectBaseMapping";

    return this._http.get<IConnectBaseMappingList[]>(url, {}).pipe(map(data => data), catchError(this.handleError) );
  }  

  saveConnectBaseMappingDetails(savedDetails: ConnectBaseMappingEditModel): Observable<any>{
    const headers = new HttpHeaders({ 'Content-Type': 'application/json' });
    
    return this._http
      .post('/api/connectBaseMapping/updateMappingDetails/', savedDetails , { headers })
      .pipe(catchError(this.handleError));

  }  
}
