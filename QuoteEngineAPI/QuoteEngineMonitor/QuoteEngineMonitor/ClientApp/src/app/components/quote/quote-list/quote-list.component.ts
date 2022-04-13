import { AfterViewInit, Component, ComponentFactory, ComponentFactoryResolver, OnInit, ViewChild, ViewChildren, ViewContainerRef } from '@angular/core';
import { animate, state, style, transition, trigger} from '@angular/animations';

import { MatDialog, MatDialogConfig } from "@angular/material/dialog";
import { MatPaginator } from '@angular/material/paginator';
import { MatSort } from '@angular/material/sort';
import { MatTableDataSource } from '@angular/material/table';

import { QuoteDetaislDialogComponent} from '../quote-details/quote-details-dialog.component';
import { IQuoteRequest } from '../models/quote-model';
import { QuoteService } from '../quote.service';

@Component({
  selector: 'quote-list',
  templateUrl: './quote-list.component.html',
  styleUrls: ['./quote-list.component.css', '../../../app-granite.component.css'],
})
export class QuoteListComponent implements OnInit, AfterViewInit {

  constructor(private dialog: MatDialog, private resolver: ComponentFactoryResolver,  private _quoteService: QuoteService ) {
      // NOP.
  }

  allQuotes: IQuoteRequest[] = [];
  error: any;
  dataSource!: MatTableDataSource<IQuoteRequest>;
  expandedRow: number | null = null;
  displayedColumns: any[] = [];
  @ViewChild(MatPaginator) paginator!: MatPaginator;
  @ViewChild(MatSort) sort!: MatSort;
  
  getDisplayedColumns(): string[] {
    return this.displayedColumns;
  }

  ngAfterViewInit() {
    this._quoteService.getQuotes().subscribe(
      data => {
        this.allQuotes = data;  // console.log("this.allQuotes", this.allQuotes);
        this.dataSource = new MatTableDataSource<IQuoteRequest>(this.allQuotes);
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

    dialogConfig.disableClose = false; dialogConfig.autoFocus = false; dialogConfig.minWidth = dialogConfig.width = "1200px";
    dialogConfig.data = this.dataSource.data[dataIndex];

    const dialogRef = this.dialog.open(QuoteDetaislDialogComponent, dialogConfig);

    dialogRef.afterClosed().subscribe(confirm => { });
  }
}
