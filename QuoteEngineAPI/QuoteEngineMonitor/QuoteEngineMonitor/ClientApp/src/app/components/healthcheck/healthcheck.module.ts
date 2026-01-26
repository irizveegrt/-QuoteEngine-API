import { NgModule } from '@angular/core';
import { BrowserAnimationsModule } from '@angular/platform-browser/animations';
import { provideHttpClient, withInterceptorsFromDi } from '@angular/common/http';
import { BrowserModule } from '@angular/platform-browser';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';

import { MatSelectModule } from '@angular/material/select';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatChipsModule } from '@angular/material/chips';
import { MatTabsModule } from '@angular/material/tabs';
import { MatInputModule } from '@angular/material/input';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MaterialModule } from '../../material.module';

import { SharedModule } from '../../shared/shared.module';

import { HealthcheckRoutingModule } from './healthcheck-routing.module';

import { HealthcheckContainerComponent } from './healthcheck-container/healthcheck-container.component';

@NgModule({ declarations: [
        HealthcheckContainerComponent,
    ],
    bootstrap: [HealthcheckContainerComponent], imports: [HealthcheckRoutingModule,
        BrowserModule,
        BrowserAnimationsModule,
        FormsModule,
        ReactiveFormsModule,
        MaterialModule,
        MatTabsModule,
        MatChipsModule,
        MatSelectModule,
        MatCheckboxModule,
        MatInputModule,
        MatFormFieldModule,
        SharedModule], providers: [provideHttpClient(withInterceptorsFromDi())] })
export class HealthcheckModule { }
