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

import { QuoteService } from './quote.service';
import { QuoteRoutingModule } from './quote-routing.module';

import { QuoteDetaislDialogComponent} from './quote-details/quote-details-dialog.component';
import { QuoteListComponent } from './quote-list/quote-list.component';
import { QuoteLocationListComponent } from './quote-location-list/quote-location-list.component';


@NgModule({
    declarations: [
        QuoteDetaislDialogComponent,
        QuoteListComponent,
        QuoteLocationListComponent
    ],
    imports: [
        QuoteRoutingModule,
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
    providers: [
        QuoteService,
    ],
    bootstrap: [QuoteListComponent]
})
export class QuoteModule { }
