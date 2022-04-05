import { Injectable } from '@angular/core';
import { CanActivate } from '@angular/router';
import { ActivatedRouteSnapshot, Router } from '@angular/router';

import { AuthorizationService } from '../services/authorization.service';


@Injectable()
export class AppRoutingGuard implements CanActivate {

  constructor(private _router: Router, private _authorizationService: AuthorizationService ) {
    // NOP.
  }
    
  canActivate(route: ActivatedRouteSnapshot): boolean {
    return true;

  //const requiredPermissions = route.data["requiredPermissions"] as Array<string>;
  //if (!requiredPermissions) { this._router.navigate(['/blocked']); return false; }

  //let checkPermissionsAsLoggedInUserOnly = route.data["checkPermissionsAsLoggedInUserOnly"] as boolean;
  //if (!checkPermissionsAsLoggedInUserOnly) checkPermissionsAsLoggedInUserOnly = false;

  //if (this._authorizationService.canViewApp())
  //  for (let i = 0; i < requiredPermissions.length; i++) {
  //    if (this._authorizationService.hasPermission(requiredPermissions[i], checkPermissionsAsLoggedInUserOnly)) return true;
  //  }

  //this._router.navigate(['/blocked']); return false;
  }
}
