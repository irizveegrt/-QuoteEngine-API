import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { QuoteService } from './quote.service';
import { AppRoutingModule } from './app-routing.module';
import { AppComponent } from './app.component';
import { QuoteListComponent } from './quote-list/quote-list.component';
import { HttpClientModule } from '@angular/common/http';
import { MaterialModule } from './material.module';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { BrowserAnimationsModule } from '@angular/platform-browser/animations';
import { QuoteLocationListComponent } from './quote-location-list/quote-location-list.component';
import { QuoteProductListComponent } from './quote-product-list/quote-product-list.component';

@NgModule({
  declarations: [
    AppComponent,
    QuoteListComponent,
    QuoteLocationListComponent,
    QuoteProductListComponent,
  ],
  exports: [MaterialModule],
  imports: [
    BrowserModule,
    AppRoutingModule,
    HttpClientModule,
    MaterialModule,
    BrowserAnimationsModule,
    FormsModule,
    ReactiveFormsModule,
  ],
  providers: [QuoteService],
  bootstrap: [AppComponent],
})
export class AppModule {}
