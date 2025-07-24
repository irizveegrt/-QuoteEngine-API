import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { BrowserModule } from '@angular/platform-browser';
import { CacheManagementComponent } from './main/cache-management.component';
import { CacheClearSelectedAddressesDialogComponent } from './dialogs/clear-selected-addresses/cache-clear-selected-addresses-dialog.component';
import { CacheClearAllDialogComponent } from './dialogs/clear-all/cache-clear-all-dialog.component';
import { CacheManagementRoutingModule } from './cache-management-routing.module';
import { CacheManagementService } from './cache-management-service.service';
import { MaterialModule } from '../../material.module';
import { FormsModule } from '@angular/forms';

@NgModule({
  declarations: [
    CacheManagementComponent,
    CacheClearSelectedAddressesDialogComponent,
    CacheClearAllDialogComponent
  ],
  imports: [
    CommonModule,
    BrowserModule,
    FormsModule,
    CacheManagementRoutingModule,
    MaterialModule
  ],
  providers: [
    CacheManagementService
  ],
  bootstrap: [CacheManagementComponent]
})
export class CacheManagementModule { }
