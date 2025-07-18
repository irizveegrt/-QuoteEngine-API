import { NgModule } from '@angular/core';
import { Routes, RouterModule } from '@angular/router';
import { CommonModule } from '@angular/common';
import { AppRoutingGuard } from '../../shared/services/app-routing-guard.service';
import { CacheManagementComponent } from './main/cache-management.component';

const cacheRoutes: Routes = [
  {
    path: 'cache-management',
    component: CacheManagementComponent,
    canActivate: [AppRoutingGuard],
    data: {
      breadcrumb: 'Cache Management'
    }
  }
]

@NgModule({
  imports: [
    RouterModule.forChild(cacheRoutes)
  ],
  exports: [RouterModule]
})
export class CacheManagementRoutingModule { }
