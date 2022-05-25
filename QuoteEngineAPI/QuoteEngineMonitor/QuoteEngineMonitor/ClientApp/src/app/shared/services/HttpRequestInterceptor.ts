import { Inject, Injectable } from '@angular/core';
import {
  HttpEvent, HttpInterceptor, HttpHandler, HttpRequest
} from '@angular/common/http';

import { Observable } from 'rxjs';

/** Inject With Credentials / base path into the request */
@Injectable()
export class HttpRequestInterceptor implements HttpInterceptor {

constructor(
    @Inject('BASE_API_URL') private baseUrl: string) {
}

  intercept(req: HttpRequest<any>, next: HttpHandler):
    Observable<HttpEvent<any>> {
    
      // console.log("interceptor: " + req.url);
      req = req.clone({
        withCredentials: true,
        url: `${this.baseUrl}${req.url}`
      });
      
      return next.handle(req);
  }
}