import { NgModule } from '@angular/core';
import { provideHttpClient, withInterceptorsFromDi } from '@angular/common/http';
import { BrowserModule } from '@angular/platform-browser';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MaterialModule } from '../../material.module';
import { SharedModule } from '../../shared/shared.module';
import { EbondedCarriersMappingService } from './ebonded-carriers-mapping.service';
import { EbondedCarriersMappingRoutingModule } from './ebonded-carriers-mapping-routing.module';
import { EbondedCarriersMappingListComponent } from './ebonded-carriers-mapping-list/ebonded-carriers-mapping-list.component';


@NgModule({ declarations: [
        EbondedCarriersMappingListComponent
    ],
    bootstrap: [EbondedCarriersMappingListComponent], imports: [EbondedCarriersMappingRoutingModule,
        BrowserModule,
        MaterialModule,
        SharedModule], providers: [
        EbondedCarriersMappingService,
        provideHttpClient(withInterceptorsFromDi())
    ] })
export class EbondedCarriersMappingModule { }
