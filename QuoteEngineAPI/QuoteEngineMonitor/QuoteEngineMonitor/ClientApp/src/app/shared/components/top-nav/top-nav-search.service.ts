import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Observable, throwError as observableThrowError } from 'rxjs';

import { ComponentBaseService } from '../../services/component-base.service';

@Injectable()
export class TopNavSerachService extends ComponentBaseService {


  constructor(private _http: HttpClient  ) {
    super();
  }
}
