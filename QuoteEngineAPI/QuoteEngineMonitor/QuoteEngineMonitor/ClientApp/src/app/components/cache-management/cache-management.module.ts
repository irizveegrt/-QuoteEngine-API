import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { BrowserModule } from '@angular/platform-browser';
import { CacheManagementComponent } from './main/cache-management.component';
import { CacheClearCarriersDialogComponent } from './dialogs/cache-clear-carriers-dialog.component';
import { CacheManagementRoutingModule } from './cache-management-routing.module';
import { CacheManagementService } from './cache-management-service.service';
import { MaterialModule } from '../../material.module';
import { FormsModule } from '@angular/forms';

@NgModule({
  declarations: [
    CacheManagementComponent,
    CacheClearCarriersDialogComponent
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
