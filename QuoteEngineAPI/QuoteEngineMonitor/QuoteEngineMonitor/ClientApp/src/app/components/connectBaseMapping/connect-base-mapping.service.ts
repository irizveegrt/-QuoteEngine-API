import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { catchError, map } from 'rxjs/operators';
import { Observable, throwError as observableThrowError } from 'rxjs';
import { ComponentBaseService } from '../../shared/services/component-base.service';
import { IConnectBaseMappingList, IConnectBaseProducts, IConnectBaseVendors } from './models/connect-base-mapping-list-model';
import { ConnectBaseMappingEditModel, ConnectBaseProductEditModel, ConnectBaseVendorEditModel } from './models/connect-base-mapping-edit-model';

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

  getAllConnectBaseProductList(): Observable<IConnectBaseProducts[]> {
    const url = "/api/connectBaseMapping/getConnectBaseProducts";

    if (this.getCache("connectBaseProducts", 30).data !== null) {
      return this.getCache("connectBaseProducts").data;
    }

    const response = this._http.get<IConnectBaseProducts[]>(url, {}).pipe(map(data => data), catchError(this.handleError));

    var expDate = new Date(Date.now());
    expDate.setMinutes(expDate.getMinutes() + 30);
    this._cache["connectBaseProducts"].data = response;
    this._cache["connectBaseProducts"].expiresOn = expDate;

    return response;
  }

  getAllConnectBaseVendorList(): Observable<IConnectBaseVendors[]> {
    const url = "/api/connectBaseMapping/getConnectBaseVendors";

    return this._http.get<IConnectBaseVendors[]>(url, {}).pipe(map(data => data), catchError(this.handleError));
  }

  saveConnectBaseMappingDetails(savedDetails: ConnectBaseMappingEditModel): Observable<any>{
    const headers = new HttpHeaders({ 'Content-Type': 'application/json' });
    
    return this._http
      .post('/api/connectBaseMapping/updateMappingDetails/', savedDetails , { headers })
      .pipe(catchError(this.handleError));

  }

  saveConnectBaseVendorDetails(savedDetails: ConnectBaseVendorEditModel): Observable<any> {
    const headers = new HttpHeaders({ 'Content-Type': 'application/json' });

    return this._http
      .post('/api/connectBaseMapping/updateVendorDetails/', savedDetails, { headers })
      .pipe(catchError(this.handleError));

  }

    saveConnectBaseProductDetails(savedDetails: ConnectBaseProductEditModel): Observable<any>{
    const headers = new HttpHeaders({ 'Content-Type': 'application/json' });
    
    return this._http
      .post('/api/connectBaseMapping/updateProductDetails/', savedDetails , { headers })
      .pipe(catchError(this.handleError));

  }

    importConnectBaseMapping(data: IConnectBaseMappingList[]): Observable<any>{
    const headers = new HttpHeaders({ 'Content-Type': 'application/json' });
    
    return this._http
      .post('/api/connectBaseMapping/import/', data , { headers })
      .pipe(catchError(this.handleError));

  }
}
