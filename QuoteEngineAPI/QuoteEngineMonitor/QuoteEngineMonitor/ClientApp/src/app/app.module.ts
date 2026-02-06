
import { NgModule, APP_INITIALIZER } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { HttpRequestInterceptor } from './shared/services/HttpRequestInterceptor';
import { AppRoutingModule } from './app-routing.module';
import { AppComponent } from './app.component';
import { HTTP_INTERCEPTORS, provideHttpClient, withInterceptorsFromDi } from '@angular/common/http';


import { BrowserAnimationsModule } from '@angular/platform-browser/animations';
import { environment } from '.././environments/environment';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MaterialModule } from './material.module';

import { LandingModule } from './landing/landing.module';
import { SharedModule } from './shared/shared.module';
import { HealthcheckModule } from './components/healthcheck/healthcheck.module';
import { QuoteModule } from './components/quote/quote.module';

import { RouteEventsService } from './shared/services/route-events.service';
import { ConnectBaseMappingModule } from './components/connectBaseMapping/connect-base-mapping.module';
import { DiaMappingModule } from './components/dia-mapping/dia-mapping.module';
import { CacheManagementModule } from './components/cache-management/cache-management.module'
import { EbondedCarriersMappingModule } from './components/ebondedCarriersMapping/ebonded-carriers-mapping.module';

@NgModule({ declarations: [
        AppComponent,
    ],
    exports: [
        MaterialModule,
        SharedModule,
        FormsModule,
        ReactiveFormsModule,
    ],
    bootstrap: [AppComponent], imports: [FormsModule,
        ReactiveFormsModule,
        BrowserModule,
        AppRoutingModule,
        BrowserAnimationsModule,
        SharedModule,
        LandingModule,
        HealthcheckModule,
        QuoteModule,
        MaterialModule,
        ConnectBaseMappingModule,
        DiaMappingModule,
        CacheManagementModule,
        EbondedCarriersMappingModule], providers: [
        { provide: "BASE_API_URL", useValue: environment.apiUrl },
        { provide: "SERVICE_API_URL", useValue: environment.serviceApiUrl },
        { provide: HTTP_INTERCEPTORS, useClass: HttpRequestInterceptor, multi: true },
        provideHttpClient(withInterceptorsFromDi()),
    ] })

export class AppModule {

  constructor(private routeEventsService: RouteEventsService){}
}
