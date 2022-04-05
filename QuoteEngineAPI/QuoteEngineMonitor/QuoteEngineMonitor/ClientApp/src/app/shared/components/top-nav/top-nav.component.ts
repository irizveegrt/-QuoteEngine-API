import { Component, OnInit } from '@angular/core';
import { Router, NavigationStart, Event as NavigationEvent  } from '@angular/router';

import { MatSnackBar } from '@angular/material/snack-bar';

import { AppPermissions } from '../../models/constants';
import { AuthorizationService } from '../../services/authorization.service';

@Component({
    selector: 'top-nav',
    templateUrl: './top-nav.component.html',
    styleUrls: ['./top-nav.component.css']
})
export class TopNavComponent implements OnInit {
  constructor(protected authorizationService: AuthorizationService, private router: Router, private snackBar: MatSnackBar) { 

    this.router.events.subscribe((event: NavigationEvent) => {
      if (event instanceof NavigationStart) {
        this.url = event.url;

        this.prevSelectedTab = this.selectedTab;

        this.selectedTab = this.url.startsWith('/vendors')      ? 1:
                           this.url.startsWith('/contracts')    ? 2:
                           this.url.startsWith('/products')     ? 3:
                           this.url.startsWith('/costcatalog') ? 4:
                           this.url.startsWith('/setting')      ? 5: 1;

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
    return this.authorizationService.hasPermission(permission) ||
           ((permission === AppPermissions.ContractScreen || permission === AppPermissions.ProductScreen) &&
           this.authorizationService.hasPermission(AppPermissions.ContractProductScreen) );
  }

  showSnackbar(msg: string) { this.snackBar.open(msg, 'Dismiss', { verticalPosition: 'top', duration:(1000*4) }); }

  // #region Event Handlers
  brandClick() { this.selectTab(1); }
  selectTab(tabIndex:number) {
    let url: string;

    this.prevSelectedTab = this.selectedTab;

    switch((this.selectedTab = tabIndex)) {
       case 1: url = "vendors"; break;
       case 2: url = "contracts"; break;
       case 3: url = "products"; break;
       case 4: url = "costcatalog"; break;
       case 5: url = "setting"; break;
        default:
          url = "vendors";
    }
    //if (url === "costcatalog") {
    //  this.showSnackbar("This menu option is not implemented, yet.");
    //  setTimeout(() => { this.selectTab(this.prevSelectedTab); }, 3000);
    //}
    //else
    this.router.navigate(["/"+ url]); 
  }
  // #endregion
}
