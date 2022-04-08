import { AfterViewInit, Component, ComponentFactory, ComponentFactoryResolver, OnInit, ViewChild, ViewChildren, ViewContainerRef } from '@angular/core';
import { animate, state, style, transition, trigger} from '@angular/animations';

import { MatDialog, MatDialogConfig } from "@angular/material/dialog";
import { MatPaginator } from '@angular/material/paginator';
import { MatSort } from '@angular/material/sort';
import { MatTableDataSource } from '@angular/material/table';

import { QuoteDetaislDialogComponent} from '../quote-details/quote-details-dialog.component';
import { QuoteLocationListComponent } from '../quote-location-list/quote-location-list.component';
import { QuoteRequestUI } from '../models/quote-model';
import { QuoteService } from '../quote.service';

@Component({
  selector: 'app-quote-list',
  templateUrl: './quote-list.component.html',
  styleUrls: ['./quote-list.component.css', '../../../app-granite.component.css'],
 animations: [
    trigger('detailExpand', [
      state('collapsed', style({height: '0', minHeight: '0'})),
      state('expanded', style({height: '*'})),
      transition('expanded <=> collapsed', animate('225ms cubic-bezier(0.4, 0.0, 0.2, 1)')),
    ]),]
})
export class QuoteListComponent implements OnInit, AfterViewInit {

  constructor(private dialog: MatDialog, private resolver: ComponentFactoryResolver,  private _quoteService: QuoteService ) {
      // NOP.
  }

  console = console;
  expandedElement: QuoteRequestUI | null = null;
  allQuotes: QuoteRequestUI[] = [];
  error: any;
  dataSource!: MatTableDataSource<QuoteRequestUI>;
  expandedRow: number | null = null;
  displayedColumns: any[] = [];
  @ViewChild(MatPaginator) paginator!: MatPaginator;
  @ViewChild(MatSort) sort!: MatSort;
  @ViewChildren('tableRow', { read: ViewContainerRef }) rowContainers;
  
  getDisplayedColumns(): string[] {
    return this.displayedColumns;
  }

  ngAfterViewInit() {
    this._quoteService.getQuotes().subscribe(
      data => {
        this.allQuotes = data;   //        console.log("this.allQuotes", this.allQuotes);
        this.dataSource = new MatTableDataSource<QuoteRequestUI>(this.allQuotes);
        this.dataSource.sort = this.sort;
      },
      error => { console.log("_quoteService.getQuotes failed", error); }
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

  /*
   * Actions.
   */
  openQuoteDetailsDialog(dataIndex: number) {
    const dialogConfig = new MatDialogConfig();

    dialogConfig.disableClose = false; dialogConfig.autoFocus = false; dialogConfig.width = "1200px";
    dialogConfig.data = this.dataSource.data[dataIndex];

    const dialogRef = this.dialog.open(QuoteDetaislDialogComponent, dialogConfig);

    dialogRef.afterClosed().subscribe(confirm => { });
  }


  insertComponent(index: number) {
    console.log('this.rowContainers', this.rowContainers);
    if (this.expandedRow != null) {
      // clear old content
      this.rowContainers.toArray()[this.expandedRow].clear();
    }

    if (this.expandedRow === index) {
      this.expandedRow = null;
    }
    else {
      const container = this.rowContainers.toArray()[index];
      const factory: ComponentFactory<QuoteLocationListComponent> = this.resolver.resolveComponentFactory(QuoteLocationListComponent);
      const inlineComponent = container.createComponent(factory);

      inlineComponent.instance.data = this.dataSource.data[index].locations;
      this.expandedRow = index;
    }
  }
}
