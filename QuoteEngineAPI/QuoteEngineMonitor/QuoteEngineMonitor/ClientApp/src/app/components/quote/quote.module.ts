import { NgModule } from '@angular/core';
import { BrowserAnimationsModule } from '@angular/platform-browser/animations';
import { HttpClientModule } from '@angular/common/http';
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

import { QuoteService } from './quote.service';
import { QuoteRoutingModule } from './quote-routing.module';

import { QuoteDetaislDialogComponent} from './quote-details/quote-details-dialog.component';
import { QuoteListComponent } from './quote-list/quote-list.component';
import { QuoteLocationListComponent } from './quote-location-list/quote-location-list.component';
import { QuoteProductListComponent } from './quote-product-list/quote-product-list.component';

@NgModule({
  declarations: [
   QuoteDetaislDialogComponent,
    QuoteListComponent,
    QuoteLocationListComponent,
    QuoteProductListComponent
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
  entryComponents: [/*VendorAddComponent*/],

  bootstrap: [QuoteListComponent]
})
export class QuoteModule { }
