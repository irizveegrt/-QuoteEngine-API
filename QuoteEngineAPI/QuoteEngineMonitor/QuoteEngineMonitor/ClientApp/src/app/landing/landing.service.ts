import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';

import { ComponentBaseService } from '../shared/services/component-base.service';

@Injectable()
export class LandingService extends ComponentBaseService {
  constructor(private _http: HttpClient) {
    super();
  }
}
