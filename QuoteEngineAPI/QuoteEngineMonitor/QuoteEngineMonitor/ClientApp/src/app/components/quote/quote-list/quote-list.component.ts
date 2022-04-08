import {
  AfterViewInit,
  Component,
  ComponentFactory,
  ComponentFactoryResolver,
  OnInit,
  ViewChild,
  ViewChildren,
  ViewContainerRef,
} from '@angular/core';
import { MatPaginator } from '@angular/material/paginator';
import { MatSort } from '@angular/material/sort';
import { MatRow, MatTableDataSource } from '@angular/material/table';
import { QuoteLocationListComponent } from '../quote-location-list/quote-location-list.component';
import { QuoteRequestUI } from '../models/quote-model';
import { QuoteService } from '../quote.service';

@Component({
  selector: 'app-quote-list',
  templateUrl: './quote-list.component.html',
  styleUrls: ['./quote-list.component.css', '../../../app-granite.component.css'],
})
export class QuoteListComponent implements OnInit, AfterViewInit {
  allQuotes: QuoteRequestUI[] = [];
  error: any;
  dataSource!: MatTableDataSource<QuoteRequestUI>;
  expandedRow: any;
  @ViewChild(MatPaginator) paginator!: MatPaginator;
  @ViewChild(MatSort) sort!: MatSort;
  @ViewChildren('tableRow', { read: ViewContainerRef }) rowContainers: MatRow[] | null = null;

  constructor(
    private resolver: ComponentFactoryResolver,
    private _quoteService: QuoteService
  ) {}
  displayedColumns: any[] = [];

  getDisplayedColumns(): string[] {
    return this.displayedColumns;
  }

  ngAfterViewInit() {
    this._quoteService.getQuotes().subscribe(
      (data) => {
        this.allQuotes = data;   //        console.log("this.allQuotes", this.allQuotes);
        this.dataSource = new MatTableDataSource<QuoteRequestUI>(this.allQuotes);
        this.dataSource.sort = this.sort;
      },
      (error) => (this.error = error)
    );
    
  }

  public doFilter = (value: string) => {
    this.dataSource.filter = value?.trim().toLocaleLowerCase();
  };

  ngOnInit(): void {
    this.displayedColumns = [
      'quoteRequestID',
      'customerName',
      'contactName',
      'quoteRequestStatus',
      'externalQuoteId',
      'createdDate',
    ];
  }

  insertComponent(index: number) {
    console.log('this.rowContainers', this.rowContainers);
    if (this.expandedRow != null) {
      // clear old content
//      this.rowContainers[this.expandedRow].clear();
    }

    if (this.expandedRow === index) {
      this.expandedRow = null;
    } else {
      const container = this.rowContainers? this.rowContainers[index]: null;
      console.log('container', container);
      const factory: ComponentFactory<any> =
        this.resolver.resolveComponentFactory(QuoteLocationListComponent);
//     const inlineComponent = container.createComponent(factory);
      console.log('container', container);

      console.log('factory', factory);

      // inlineComponent.instance.user = this.dataSource.data[index].name;
      // inlineComponent.instance.weight = this.dataSource.data[index].weight;
 //     inlineComponent.instance.data = this.dataSource.data[index].locations;
  //    console.log('inlineComponent', inlineComponent);
 //     this.expandedRow = index;
    }
  }
}
