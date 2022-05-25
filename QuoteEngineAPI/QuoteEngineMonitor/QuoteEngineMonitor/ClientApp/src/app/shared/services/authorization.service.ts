import { Injectable } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';

import { AppPermissions, AppRoles } from '../../shared/models/constants';

import { UserService } from './user.service';
import { User } from '../models/user';

@Injectable()
export class AuthorizationService {
  public user: User | null = null;

  public get userName(): string {
    return this.user ? this.user?.firstName + " " + this.user?.lastName: (console.log('auth user not set'), '');
  }

  public get activePersona(): User | null {
    //return (this.user.impersonatedUser !== null && this.user.impersonatedUser !== undefined) ? this.user.impersonatedUser : this.user;
    return this.user;
  }

  public get isAuthenticated(): boolean { return this.user !== null; }


  constructor(private _snackBar: MatSnackBar,  private _userService: UserService ) { /* NOP */ }


  loadUser(): Promise<User | null> {
    return this._userService.getUser().toPromise()
      .then(user => {

        if (user === null) {
          this._snackBar.open('Failed to load Employee.', 'dismiss', { verticalPosition: 'top', duration:(1000*4) });
          return null;
        }

        this.user = new User(user); console.log("USER", this.user);

        return this.user;       
      });
  }

  public hasPermission(permissionGuid: string, checkPermissionsAsLoggedInUserOnly = false): boolean {
     //console.log("this.user.permissions.includes["+ permissionGuid +"]", this.user?.permissions);

     return this.user !== null && this.user.permissions.includes(permissionGuid.toLowerCase());
  }

  public canViewApp(): boolean {
    let canView = false;
    if (this.user && this.user.roles) {
      this.user.roles.forEach((r) => {  if (!canView && (r.name === AppRoles[AppRoles.CmsReader] || r.name === AppRoles[AppRoles.CmsEditor] || r.name === AppRoles[AppRoles.CmsSuperEditor] || r.name === AppRoles[AppRoles.CmsAdmin])) { canView = true; } });
    }
 
    return canView;
  }

  public canEdit(): boolean {
    let canEdit = false;
    if (this.user && this.user.roles) {
      this.user.roles.forEach((r) => {  if (!canEdit && (r.name === AppRoles[AppRoles.CmsEditor] || r.name === AppRoles[AppRoles.CmsSuperEditor] || r.name === AppRoles[AppRoles.CmsAdmin])) { canEdit = true; } });
    }
 
    return canEdit;
  }

  public canUpload(): boolean {
    let canUpload = false;
    if (this.user && this.user.roles) {
      this.user.roles.forEach((r) => {  if (!canUpload && /* this.hasPermission(AppPermissions.BulkUpload) &&*/ (r.name === AppRoles[AppRoles.CmsSuperEditor] || r.name === AppRoles[AppRoles.CmsAdmin])) { canUpload = true; } });
    }
 
    return canUpload;
  }
}
