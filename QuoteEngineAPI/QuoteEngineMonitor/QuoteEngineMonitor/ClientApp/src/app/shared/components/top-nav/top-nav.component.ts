import { ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { Router, NavigationStart, Event as NavigationEvent  } from '@angular/router';

import { MatSnackBar } from '@angular/material/snack-bar';

import { AppPermissions } from '../../models/constants';
import { AuthorizationService } from '../../services/authorization.service';

@Component({
    selector: 'top-nav',
    templateUrl: './top-nav.component.html',
    styleUrls: ['./top-nav.component.css'],
    standalone: false
})
export class TopNavComponent implements OnInit {
  constructor(protected authorizationService: AuthorizationService, private router: Router, private snackBar: MatSnackBar,
    private readonly changeDetectorRef: ChangeDetectorRef
  ) { 

    this.router.events.subscribe((event: NavigationEvent) => {
      if (event instanceof NavigationStart) {
        this.url = event.url;

        this.prevSelectedTab = this.selectedTab;

        this.selectedTab = this.url.startsWith('/healthcheck') ? 1:
                           this.url.startsWith('/quotes')      ? 2:
                           this.url.startsWith('/connectbasemapping')     ? 4:
                           this.url.startsWith('/diamapping') ? 5 :
                           this.url.startsWith('/cache-management') ? 6 :
                           this.url.startsWith('/ebonded-carriers-mapping') ? 7 :
                           this.url.startsWith('/setting')     ? 3: 1;                           

      }
    });
  }

  public appPermissions = AppPermissions;

  url = "";
  selectedTab = 1;
  prevSelectedTab = 1;
  userName: string = this.authorizationService.userName || "Anonymous";

  ngOnInit() { /* NOP */ } 

  hasPermission(permission: AppPermissions) {
    return true;
  }

  ngAfterContentChecked(): void {
    this.changeDetectorRef.detectChanges();
  }

  showSnackbar(msg: string) { this.snackBar.open(msg, 'Dismiss', { verticalPosition: 'top', duration:(1000*4) }); }

  brandClick() { this.selectTab(1); }
  selectTab(tabIndex:number) {
    let url: string;

    this.prevSelectedTab = this.selectedTab;

    switch((this.selectedTab = tabIndex)) {
       case 1: url = "healthcheck"; break;
       case 2: url = "quotes"; break;
       case 3: url = "setting"; break;
       case 4: url = "connectbasemapping"; break;
       case 5: url = "diamapping"; break;
       case 6: url = "cache-management"; break;
       case 7: url = "ebonded-carriers-mapping"; break;
        default:
          url = "healthcheck";
    }
    this.router.navigate(["/"+ url]); 
  }
}
