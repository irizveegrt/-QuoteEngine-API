import { Injectable } from '@angular/core';
import { Location } from '@angular/common';
import { Router, RouterEvent, NavigationEnd,RoutesRecognized  } from '@angular/router';

import { BehaviorSubject } from 'rxjs';
import {filter, pairwise} from 'rxjs/operators';
 
@Injectable()
export class RouteEventsService {
  constructor(private router: Router, private location: Location) {
    this.router.events.pipe( filter(e => e instanceof RoutesRecognized), pairwise(), ).subscribe((event: any[]) => { this.previousRoutePath.next(event[0].urlAfterRedirects); });
  }

  public previousRoutePath = new BehaviorSubject<string>('');
  
  public getPreviousUrl() { return this.previousRoutePath.value; }    
}
