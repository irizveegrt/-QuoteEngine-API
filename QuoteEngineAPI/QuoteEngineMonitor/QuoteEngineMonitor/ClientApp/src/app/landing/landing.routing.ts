import { NgModule } from '@angular/core';
import { Routes, RouterModule } from '@angular/router';

import { BlockedComponent } from './blocked.component';

const LandingRoutes: Routes = [
  {
    path: 'blocked',
    component: BlockedComponent,
    data: {
      breadcrumb: 'Access Denied',
    },
  }
];

@NgModule({
  imports: [RouterModule.forChild(LandingRoutes)],
  exports: [RouterModule]
})
export class LandingRoutingModule { }
