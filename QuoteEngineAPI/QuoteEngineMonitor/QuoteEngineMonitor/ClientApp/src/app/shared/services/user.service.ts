
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { of, forkJoin, Observable, Subject } from 'rxjs';
import { catchError, shareReplay, publishReplay, refCount, map } from 'rxjs/operators';

import { User } from '../models/user';
import { ComponentBaseService } from './component-base.service';

@Injectable()
export class UserService extends ComponentBaseService {

    constructor(private _http: HttpClient) {
      super();
    }

    getUser(): Observable<User | null> {
        return this._http.get<User>('/api/User').pipe( catchError(err => { return of(null); })  );
    }
}
