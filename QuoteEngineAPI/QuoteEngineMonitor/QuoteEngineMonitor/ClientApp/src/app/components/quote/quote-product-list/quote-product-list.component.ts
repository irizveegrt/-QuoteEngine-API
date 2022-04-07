import {
  AfterViewInit,
  Component,
  ComponentFactory,
  ComponentFactoryResolver,
  Input,
  OnInit,
  ViewChild,
  ViewChildren,
  ViewContainerRef,
} from '@angular/core';
import { MatPaginator } from '@angular/material/paginator';
import { MatSort } from '@angular/material/sort';
import { MatTable, MatRow, MatTableDataSource } from '@angular/material/table';
import { QuoteRequestUI } from '../models/quote-model';
import { QuoteService } from '../quote.service';

@Component({
  selector: 'app-quote-product-location-list',
  templateUrl: './quote-product-list.component.html',
  styleUrls: ['./quote-product-list.component.scss'],
})
export class QuoteProductListComponent implements OnInit, AfterViewInit {
  allQuotes: QuoteRequestUI[] = [];
  error: any;
  dataSource!: MatTableDataSource<any>;
  expandedRow: any;
  @ViewChild(MatPaginator) paginator!: MatPaginator;
  @ViewChild(MatSort) sort!: MatSort;
  @ViewChildren('tableRow', { read: ViewContainerRef }) rowContainers: MatRow[] | null = null ;
  @Input() data: any;
  constructor(
    private resolver: ComponentFactoryResolver,
    private _quoteService: QuoteService
  ) {}
  displayedColumns: any[] = [];

  getDisplayedColumns(): string[] {
    return this.displayedColumns;
  }

  ngAfterViewInit() {
    // this._quoteService.getQuotes().subscribe(
    //   (data) => {
    //     this.allQuotes = data;
    //     this.dataSource = new MatTableDataSource(this.allQuotes);
    //     console.log(data);
    //   },

    //   (error) => (this.error = error)
    // );
    // this.dataSource.paginator = this.paginator;
    console.log(this.data);
    this.dataSource = new MatTableDataSource(this.data);
    this.dataSource.sort = this.sort;
  }

  public doFilter = (value: string) => {
    this.dataSource.filter = value?.trim().toLocaleLowerCase();
  };

  ngOnInit(): void {
    this.displayedColumns = [
      'graniteQuoteLocationProductID',
      'productFamily',
      'productType',
      'accessType',
      'ipType',
    ];
  }
}
