import { Inject, Injectable } from '@angular/core';
import {
  HttpEvent, HttpInterceptor, HttpHandler, HttpRequest
} from '@angular/common/http';

import { Observable } from 'rxjs';

/** Inject With Credentials / base path into the request */
@Injectable()
export class HttpRequestInterceptor implements HttpInterceptor {

  constructor(
    @Inject('BASE_API_URL') private baseUrl: string,
    @Inject('SERVICE_API_URL') private serviceUrl: string
  )
  { }

  intercept(req: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    if (req.url.includes("/serviceapi")) {
      req = req.clone({
        withCredentials: true,
<<<<<<< HEAD
        url: `${this.serviceUrl}${req.url.replace('/serviceapi','')}`
=======
        url: `${this.serviceUrl}${req.url}`
>>>>>>> 5446584b (Adding logic to disable Ebonded Carrier APIs.)
      }); 
    }
    else {
      req = req.clone({
        withCredentials: true,
        url: `${this.baseUrl}${req.url}`
      }); 
    }

    return next.handle(req);
  }
}
