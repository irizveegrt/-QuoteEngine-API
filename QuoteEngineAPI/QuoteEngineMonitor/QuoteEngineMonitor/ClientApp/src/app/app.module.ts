
import { NgModule, APP_INITIALIZER } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { HttpRequestInterceptor } from './shared/services/HttpRequestInterceptor';
import { AppRoutingModule } from './app-routing.module';
import { AppComponent } from './app.component';
import {HttpClientModule, HTTP_INTERCEPTORS} from '@angular/common/http';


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

@NgModule({
  declarations: [
    AppComponent,
  ],
  exports: [
    MaterialModule,
    SharedModule,
    FormsModule,
    ReactiveFormsModule,
  ],
  imports: [
    FormsModule,    
    ReactiveFormsModule,     
    BrowserModule,
    HttpClientModule,
    AppRoutingModule,
    BrowserAnimationsModule,
    SharedModule,
    LandingModule,
    HealthcheckModule,
    QuoteModule,
    MaterialModule,
    ConnectBaseMappingModule
  ],
  providers: [
    { provide: "BASE_API_URL", useValue: environment.apiUrl },    
    { provide: HTTP_INTERCEPTORS, useClass: HttpRequestInterceptor, multi: true },
  ],
  bootstrap: [AppComponent]
})

export class AppModule {

  constructor(private routeEventsService: RouteEventsService){}
}
