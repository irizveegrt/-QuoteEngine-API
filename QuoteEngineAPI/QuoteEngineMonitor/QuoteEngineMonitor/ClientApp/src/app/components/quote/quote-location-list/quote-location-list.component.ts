import { Component, Input, OnInit, ViewChild } from '@angular/core';

import { MatSort } from '@angular/material/sort';
import { MatTable, MatRow, MatTableDataSource } from '@angular/material/table';
import { IQuoteRequest, IQuoteLocation, IQuoteLocationProduct, IQuoteLocationProductRouter } from '../models/quote-model';
import { QuoteService } from '../quote.service';

@Component({
  selector: 'quote-location-list',
  templateUrl: './quote-location-list.component.html',
  styleUrls: ['./quote-location-list.component.css'],
})
export class QuoteLocationListComponent implements OnInit {

  constructor(private quoteService: QuoteService) {  }

  locations: IQuoteLocation[] = [];
  dataSource!: MatTableDataSource<IQuoteLocation>;
  expandedElement!: IQuoteLocation | null;

  @ViewChild(MatSort) sort!: MatSort;

  @Input() quoteRequest!: IQuoteRequest;

  displayedColumns: string[] = ['name', 'address', 'phone', 'notes']
  innerDisplayedColumns = ['street', 'zipCode', 'city'];

  ngOnInit() {
    this.locations = [];      console.log("this.quoteRequest", this.quoteRequest);
    this.quoteRequest.locations.forEach((locationX) => {
      const location = Object.assign({}, locationX);

      location.address += " "+ locationX.city +" "+ locationX.state +" "+ locationX.zip;
      location.products = new MatTableDataSource<IQuoteLocationProduct>(locationX.products as IQuoteLocationProduct[]);

      this.locations.push(location);
    });

    console.log("this.locations", this.locations);
    this.dataSource = new MatTableDataSource(this.locations);
    this.dataSource.sort = this.sort;
  }

  public doFilter = (value: string) => {
    this.dataSource.filter = value?.trim().toLocaleLowerCase();
  };
}
