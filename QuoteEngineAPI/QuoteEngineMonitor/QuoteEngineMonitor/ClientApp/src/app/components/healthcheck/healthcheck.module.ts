import { NgModule } from '@angular/core';
import { BrowserAnimationsModule } from '@angular/platform-browser/animations';
import { HttpClientModule } from '@angular/common/http';
import { BrowserModule } from '@angular/platform-browser';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';

import { MatLegacySelectModule as MatSelectModule } from '@angular/material/legacy-select';
import { MatLegacyCheckboxModule as MatCheckboxModule } from '@angular/material/legacy-checkbox';
import { MatLegacyChipsModule as MatChipsModule } from '@angular/material/legacy-chips';
import { MatLegacyTabsModule as MatTabsModule } from '@angular/material/legacy-tabs';
import { MatLegacyInputModule as MatInputModule } from '@angular/material/legacy-input';
import { MatLegacyFormFieldModule as MatFormFieldModule } from '@angular/material/legacy-form-field';
import { MaterialModule } from '../../material.module';

import { SharedModule } from '../../shared/shared.module';

import { HealthcheckRoutingModule } from './healthcheck-routing.module';

import { HealthcheckContainerComponent } from './healthcheck-container/healthcheck-container.component';

@NgModule({
    declarations: [
        HealthcheckContainerComponent,
    ],
    imports: [
        HealthcheckRoutingModule,
        HttpClientModule,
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
        SharedModule,
    ],
    providers: [],
    bootstrap: [HealthcheckContainerComponent]
})
export class HealthcheckModule { }
