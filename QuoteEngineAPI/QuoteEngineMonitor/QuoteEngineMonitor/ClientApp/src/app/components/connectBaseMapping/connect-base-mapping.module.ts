import { NgModule } from '@angular/core';
import { provideHttpClient, withInterceptorsFromDi } from '@angular/common/http';
import { BrowserModule } from '@angular/platform-browser';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MaterialModule } from '../../material.module';
import { SharedModule } from '../../shared/shared.module';
import { ConnectBaseMappingService } from './connect-base-mapping.service';
import { ConnectBaseMappingRoutingModule } from './connect-base-mapping-routing.module';
import { ConnectBaseMappingListComponent } from './connect-base-mapping-list/connect-base-mapping-list.component';
import { ConnectBaseMappingDetailsDialogComponent } from './connect-base-mapping-edit/connect-base-mapping-edit-dialog.component';
import { ConnectBaseVendorEditComponent } from '../connectBaseMapping/connect-base-vendor-edit/connect-base-vendor-edit.component';
import { ConnectBaseProductEditDialogComponent } from './connect-base-product-edit/connect-base-product-edit-dialog.component';


@NgModule(
  {
    declarations: [
    ConnectBaseMappingListComponent,
    ConnectBaseMappingDetailsDialogComponent,
    ConnectBaseVendorEditComponent,
    ConnectBaseProductEditDialogComponent
    ],
    bootstrap: [ConnectBaseMappingListComponent],
    imports: [
      ConnectBaseMappingRoutingModule,
      BrowserModule,
      FormsModule,
      ReactiveFormsModule,
      MaterialModule,
      SharedModule
    ],
    providers: [
      ConnectBaseMappingService,
      provideHttpClient(withInterceptorsFromDi()),
     ]
  }
)
export class ConnectBaseMappingModule { }
