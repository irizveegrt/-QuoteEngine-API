import { NgModule } from '@angular/core';
import { Routes, RouterModule } from '@angular/router';
import { AppRoutingGuard } from '../../shared/services/app-routing-guard.service';
import { ConnectBaseMappingListComponent } from './connect-base-mapping-list/connect-base-mapping-list.component';

const ConnectBaseRoutes:  Routes = [
  {
    path: 'connectbasemapping',
    component: ConnectBaseMappingListComponent,
    canActivate: [AppRoutingGuard],
    data: {
      breadcrumb: 'Connect Base Mapping List',
      requiredPermissions: []
    },
  }
];

@NgModule({
    imports: [RouterModule.forChild(ConnectBaseRoutes)],
    exports: [RouterModule]
})
export class ConnectBaseMappingRoutingModule { }
