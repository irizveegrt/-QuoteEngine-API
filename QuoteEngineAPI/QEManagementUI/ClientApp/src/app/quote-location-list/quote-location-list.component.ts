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
import { MatTable, MatTableDataSource } from '@angular/material/table';
import { QuoteRequestUI } from '../quote-model';
import { QuoteProductListComponent } from '../quote-product-list/quote-product-list.component';
import { QuoteService } from '../quote.service';

@Component({
  selector: 'app-quote-location-list',
  templateUrl: './quote-location-list.component.html',
  styleUrls: ['./quote-location-list.component.scss'],
})
export class QuoteLocationListComponent implements OnInit, AfterViewInit {
  allQuotes: QuoteRequestUI[] = [];
  error: any;
  dataSource!: MatTableDataSource<any>;
  expandedRow: any;
  @ViewChild(MatPaginator) paginator!: MatPaginator;
  @ViewChild(MatSort) sort!: MatSort;
  @ViewChildren('tableRow', { read: ViewContainerRef }) rowContainers;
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
    this.dataSource = new MatTableDataSource(this.data);
    this.dataSource.sort = this.sort;
  }

  public doFilter = (value: string) => {
    this.dataSource.filter = value?.trim().toLocaleLowerCase();
  };

  ngOnInit(): void {
    this.displayedColumns = [
      'quoteLocationID',
      'quoteRequestDetailStatus',
      'name',
      'address',
      'notes',
    ];
  }

  insertComponent(index: number) {
    console.log('this.rowContainers', this.rowContainers);
    if (this.expandedRow != null) {
      // clear old content
      this.rowContainers.toArray()[this.expandedRow].clear();
    }

    if (this.expandedRow === index) {
      this.expandedRow = null;
    } else {
      const container = this.rowContainers.toArray()[index];
      // console.log('container', container);
      const factory: ComponentFactory<any> =
        this.resolver.resolveComponentFactory(QuoteProductListComponent);
      const inlineComponent = container.createComponent(factory);
      // console.log('container', container);

      //  console.log('factory', factory);

      inlineComponent.instance.data = this.dataSource.data[index].products;
      // console.log('inlineComponent', inlineComponent);
      this.expandedRow = index;
    }
  }
}
