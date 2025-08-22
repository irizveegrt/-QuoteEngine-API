import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { catchError, map } from 'rxjs/operators';
import { Observable, throwError as observableThrowError } from 'rxjs';
import { ComponentBaseService } from '../../shared/services/component-base.service';
import { IEbondedCarriersMappingList } from './models/ebonded-carriers-mapping-list-model';


@Injectable()
export class EbondedCarriersMappingService extends ComponentBaseService {

  constructor(private _http: HttpClient) { super(); }

  private handleError(res: HttpErrorResponse | any) {
    console.error(res.error || res.body.error);
    return observableThrowError(res.error || 'Server error');
  }

    getAllEbondedCarriersMappingList(): Observable  <IEbondedCarriersMappingList[]> {
    const url = "/serviceapi/api/ebondedcarriers/carrierDetails";
    return this._http.get<IEbondedCarriersMappingList[]>(url, {}).pipe(map(data => data), catchError(this.handleError) );
  }

    saveCarrierDetails(savedDetails: IEbondedCarriersMappingList[]): Observable<any>{

    const headers = new HttpHeaders({ 'Content-Type': 'application/json' });    
    const url = "/serviceapi/api/ebondedcarriers/saveCarrierDetails";

    return this._http
      .post(url, savedDetails , { headers })
      .pipe(catchError(this.handleError));
  }

}
