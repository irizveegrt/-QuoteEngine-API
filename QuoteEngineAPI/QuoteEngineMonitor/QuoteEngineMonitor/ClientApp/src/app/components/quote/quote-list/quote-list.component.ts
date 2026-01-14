import { AfterViewInit, Component, OnInit, ViewChild, ChangeDetectorRef } from '@angular/core';

import { MatLegacyDialog as MatDialog, MatLegacyDialogConfig as MatDialogConfig } from "@angular/material/legacy-dialog";
import { MatDatepickerInputEvent } from '@angular/material/datepicker';
import { MatSort } from '@angular/material/sort';
import { MatLegacyTableDataSource as MatTableDataSource } from '@angular/material/legacy-table';
import { MatLegacySnackBar as MatSnackBar } from '@angular/material/legacy-snack-bar';

import { KeyValuePair } from '../../../shared/models/keyValuePair';
import { QuoteDetaislDialogComponent} from '../quote-details/quote-details-dialog.component';
import { IQuoteRequest } from '../models/quote-model';
import { QuoteService } from '../quote.service';

@Component({
  selector: 'quote-list',
  templateUrl: './quote-list.component.html',
  styleUrls: ['./quote-list.component.css', '../../../app-granite.component.css'],
})
export class QuoteListComponent implements OnInit {
  
  constructor(private quoteService: QuoteService, private dialog: MatDialog, private snackBar: MatSnackBar, private readonly changeDetectorRef: ChangeDetectorRef) {
      // NOP. 
  }

  public isLoading = false;
  quoteStatusList: KeyValuePair<number, string>[] = [];
  allQuotes: IQuoteRequest[] = [];
  dataSource!: MatTableDataSource<IQuoteRequest>;
  filterValue = "";
  expandedRow: number | null = null;
  displayedColumns:string[] =  ['quoteRequestID', 'quoteRequestStatus', 'userEmail', 'customerName', 'contactName', 'email', 'phone', 'externalQuoteId', 'createdDate'];
  @ViewChild(MatSort) sort!: MatSort;

  today = new Date();
  minDate = new Date(2022, 0, 1);
  maxDate = new Date();
  endDate = new Date();
  savedEndDate = new Date();
  startDate = new Date();
  savedStartDate = new Date();

  ngOnInit() {
    this.startDate.setDate(this.today.getDate() - 7);
    this.savedStartDate = new Date(this.startDate);
    this.loadQuotes(this.startDate, this.endDate);
  }

  showSnackbar(msg: string, panelClass?:string, duration?:number) { this.snackBar.open(msg, 'Dismiss', { verticalPosition: 'top', panelClass:panelClass? panelClass: "", duration:(1000*(duration? duration: 4)) }); }

  loadQuotes(startDate?: Date, endDate?: Date) {
    this.isLoading = true;
    this.quoteService.getAllQuoteStatusList("Quote Request").subscribe(
      data => {
        this.quoteStatusList = data;
        this.isLoading = false;
        this.changeDetectorRef.detectChanges();
      },
      error => {
        console.log("_quoteService.getAllQuoteStatusList failed", error);
        this.isLoading = false;
      }
    );  


    this.quoteService.getQuotes(startDate, endDate).subscribe(
      data => {
        this.allQuotes = data;
        this.dataSource = new MatTableDataSource<IQuoteRequest>(this.allQuotes);
        this.dataSource.sort = this.sort;
        this.isLoading = false;
      },
      error => {
        console.log("_quoteService.getQuotes failed", error);
        this.isLoading = false;
      }
    );  
  }

  /*
   * Actions.
   */
  dateChange(event:MatDatepickerInputEvent<Date>, isStartDate: Boolean) {
    const m = "The Start Date must preceed End Date."; // console.log("Start Date ["+ this.startDate +"], End Date ["+ this.endDate +"]");

    if (this.startDate > this.endDate) {
      if (isStartDate) this.startDate = new Date(this.savedStartDate); else this.endDate = new Date(this.savedEndDate);

      this.showSnackbar(m); 
    }
    else {
      if (isStartDate) this.savedStartDate = new Date(this.startDate); else this.savedEndDate = new Date(this.endDate);

      this.loadQuotes(this.startDate, this.endDate);
    }
  }

  statusChange(statusId: number) {
    if (statusId) {
      const statuses = this.quoteStatusList.filter((x) => x.key === statusId);
      if (statuses && statuses.length) {
        const status = statuses[0].value;
        const quotes = this.allQuotes.filter((x) => x.quoteRequestStatus === status);
        this.dataSource = new MatTableDataSource<IQuoteRequest>(quotes);
      }
    }
    else {
       this.dataSource = new MatTableDataSource<IQuoteRequest>(this.allQuotes);

    }

    this.dataSource.filter = this.filterValue.trim().toLowerCase();
  }

  applyFilter(event: Event) {
    this.filterValue = (event.target as HTMLInputElement).value;
    this.dataSource.filter = this.filterValue.trim().toLowerCase();
  }

  openQuoteDetailsDialog(dataIndex: number) {
    const dialogConfig = new MatDialogConfig();

    dialogConfig.disableClose = false; dialogConfig.autoFocus = false; dialogConfig.minWidth = dialogConfig.width = "1200px";
    dialogConfig.data = this.dataSource.data[dataIndex];

    const dialogRef = this.dialog.open(QuoteDetaislDialogComponent, dialogConfig);

    dialogRef.afterClosed().subscribe(confirm => { });
  }
}
