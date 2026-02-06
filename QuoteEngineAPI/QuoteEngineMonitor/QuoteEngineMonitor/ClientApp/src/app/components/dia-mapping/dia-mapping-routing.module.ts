import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { DiaMappingComponent } from './dia-mapping-component/dia-mapping.component';
import { AppRoutingGuard } from '../../shared/services/app-routing-guard.service';

const routes: Routes = [
  {
    path: 'diamapping',
    component: DiaMappingComponent,
    canActivate: [AppRoutingGuard],
    data: {
      breadcrumb: 'DIA Mapping List',
      requiredPermissions: []
    },
  }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class DiaMappingRoutingModule { }
