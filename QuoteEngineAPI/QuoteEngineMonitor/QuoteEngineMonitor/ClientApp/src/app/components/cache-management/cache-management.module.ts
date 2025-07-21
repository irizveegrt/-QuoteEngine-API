import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { CacheManagementComponent } from './main/cache-management.component';
import { CacheManagementRoutingModule } from './cache-management-routing.module';
import { CacheManagementService } from './cache-management-service.service';
import { MaterialModule } from '../../material.module';

@NgModule({
  declarations: [
    CacheManagementComponent
  ],
  imports: [
    CommonModule,
    CacheManagementRoutingModule,
    MaterialModule
  ],
  providers: [
    CacheManagementService
  ],
  bootstrap: [CacheManagementComponent]
})
export class CacheManagementModule { }
