import { NgModule } from '@angular/core';
import { Routes, RouterModule } from '@angular/router';
import { AppRoutingGuard } from '../../shared/services/app-routing-guard.service';
import { EbondedCarriersMappingListComponent } from './ebonded-carriers-mapping-list/ebonded-carriers-mapping-list.component';

const ConnectBaseRoutes:  Routes = [
  {
    // path: 'ebondedcarriersmapping',
    path: 'ebonded-carriers-mapping',
    component: EbondedCarriersMappingListComponent,
    canActivate: [AppRoutingGuard],
    data: {
      breadcrumb: 'Ebonded Carriers Mapping',
      requiredPermissions: []
    },
  }
];

@NgModule({
    imports: [RouterModule.forChild(ConnectBaseRoutes)],
    exports: [RouterModule]
})
export class EbondedCarriersMappingRoutingModule { }
