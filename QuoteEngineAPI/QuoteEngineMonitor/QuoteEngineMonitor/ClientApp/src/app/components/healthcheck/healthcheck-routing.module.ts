import { NgModule } from '@angular/core';
import { Routes, RouterModule } from '@angular/router';

import { AppRoutingGuard } from '../../shared/services/app-routing-guard.service';
import { AppPermissions } from '../../shared/models/constants';

import { HealthcheckContainerComponent } from './healthcheck-container/healthcheck-container.component';

const HealthcheckRoutes:  Routes = [
{
    path: 'quotes',
    component: HealthcheckContainerComponent,
    canActivate: [AppRoutingGuard],
    data: {
      breadcrumb: 'Healthcheck',
      requiredPermissions: []
    },
  }
];

@NgModule({
    imports: [RouterModule.forChild(HealthcheckRoutes)],
    exports: [RouterModule]
})
export class QuoteRoutingModule { }
