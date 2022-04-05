import { NgModule } from '@angular/core';
import { Routes, RouterModule } from '@angular/router';

import { AppRoutingGuard } from '../../shared/services/app-routing-guard.service';
import { AppPermissions } from '../../shared/models/constants';

import { QuoteListComponent } from '../../components/quote/quote-list/quote-list.component';

const QuoteRoutes:  Routes = [
  {
    path: 'quotes',
    component: QuoteListComponent,
    canActivate: [AppRoutingGuard],
    data: {
      breadcrumb: 'Quote List',
      requiredPermissions: [AppPermissions.VendorScreen]
    },
  },
  {
    path: 'quotes/:id',
    component: QuoteListComponent,
    canActivate: [AppRoutingGuard],
    data: {
      breadcrumb: 'Quote Edit',
      requiredPermissions: [AppPermissions.VendorScreen, AppPermissions.ContractScreen, AppPermissions.ProductScreen]
    }
  }
];

@NgModule({
    imports: [RouterModule.forChild(QuoteRoutes)],
    exports: [RouterModule]
})
export class QuoteRoutingModule { }
