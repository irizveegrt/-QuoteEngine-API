import {
  ChangeDetectorRef,
  Component,
  Input,
  OnInit,
  ViewChild,
  ViewChildren,
  QueryList,
} from '@angular/core';
import {
  animate,
  state,
  style,
  transition,
  trigger,
} from '@angular/animations';

import { MatSort } from '@angular/material/sort';
import { MatLegacyTable as MatTable, MatLegacyRow as MatRow, MatLegacyTableDataSource as MatTableDataSource } from '@angular/material/legacy-table';
import {
  IQuoteRequest,
  IQuoteLocation,
  IQuoteLocationProduct,
  IQuoteLocationProductRouter,
} from '../models/quote-model';
import { QuoteService } from '../quote.service';

@Component({
  selector: 'quote-location-list',
  templateUrl: './quote-location-list.component.html',
  styleUrls: ['./quote-location-list.component.css'],
  animations: [
    trigger('detailExpand', [
      state('collapsed', style({ height: '0px', minHeight: '0' })),
      state('expanded', style({ height: '*' })),
      transition(
        'expanded <=> collapsed',
        animate('225ms cubic-bezier(0.4, 0.0, 0.2, 1)')
      ),
    ]),
  ],
})
export class QuoteLocationListComponent implements OnInit {
  constructor(
    private quoteService: QuoteService,
    private changeDetector: ChangeDetectorRef
  ) {}

  locations: IQuoteLocation[] = [];
  dataSource!: MatTableDataSource<IQuoteLocation>;
  expandedElement!: IQuoteLocation | null;

  @ViewChild(MatSort) sort!: MatSort;
  @ViewChildren('innerSort') innerSort!: QueryList<MatSort>;
  @ViewChildren('innerTables') innerTables!: QueryList<
    MatTable<IQuoteLocationProduct>
  >;

  @Input() quoteRequest!: IQuoteRequest;

  displayedColumns: string[] = ['name', 'address', 'phone', 'notes'];
  innerDisplayedColumns = [
    'ProductFamily',
    'ProductType',
    'AccessType',
    'AccessType2',
    'MinSpeed',
    'IpType',
    'IpBlock',
    'Term',
    'Router',
    'Status',
  ];

  ngOnInit() {
    this.locations = []; //  console.log("this.quoteRequest", this.quoteRequest);
    this.quoteRequest.locations.forEach((locationX) => {
      const location = Object.assign({}, locationX);

      location.address +=
        ' ' + locationX.city + ' ' + locationX.state + ' ' + locationX.zip;

      if (locationX.products)
        (locationX.products as IQuoteLocationProduct[]).forEach((productX) => {
          productX.router =
            productX.routerInfo && productX.routerInfo.routerModelNumber
              ? productX.routerInfo.routerModelNumber +
                (productX.routerInfo.routerPartNumber
                  ? ' / ' + productX.routerInfo.routerPartNumber
                  : '')
              : 'n/a';
        });

      location.products = new MatTableDataSource<IQuoteLocationProduct>(
        locationX.products as IQuoteLocationProduct[]
      );

      this.locations.push(location);
    });

    this.dataSource = new MatTableDataSource(this.locations);
    this.dataSource.sort = this.sort;
  }

  toggleRow(element: IQuoteLocation) {
    element.products &&
    (element.products as MatTableDataSource<IQuoteLocationProduct>).data.length
      ? (this.expandedElement =
          this.expandedElement === element ? null : element)
      : null;
    this.changeDetector.detectChanges();
    this.innerTables.forEach(
      (table, index) =>
        ((table.dataSource as MatTableDataSource<IQuoteLocationProduct>).sort =
          this.innerSort.toArray()[index])
    );
  }

  public doFilter = (value: string) => {
    this.dataSource.filter = value?.trim().toLocaleLowerCase();
  };
}
