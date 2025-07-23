import { Component, OnInit, ViewChild } from '@angular/core';
import { CacheManagementService } from '../cache-management-service.service';
import { MatTableDataSource } from '@angular/material/table';
import { IDBCacheRecord } from '../models/cache-models';
import { MatSort } from '@angular/material/sort';
import { MatPaginator } from '@angular/material/paginator';
import { MatDialog, MatDialogConfig } from "@angular/material/dialog";
import { MatSnackBar } from '@angular/material/snack-bar';
import { CacheClearCarriersDialogComponent } from '../dialogs/cache-clear-carriers-dialog.component';

@Component({
  selector: 'app-cache-management',
  templateUrl: './cache-management.component.html',
  styleUrls: ['./cache-management.component.css']
})
export class CacheManagementComponent implements OnInit {

  cacheTableSource!: MatTableDataSource<IDBCacheRecord>;
  recordsToClear: IDBCacheRecord[] = [];
  displayedColumns: string[] = ['IsChecked', 'Address1', 'City', 'State', 'ZipCode', 'API'];
  isLoading = false;
  filterValue = "";

  @ViewChild(MatSort) sort!: MatSort;
  @ViewChild(MatPaginator) paginator!: MatPaginator;

  constructor(
    private cacheManagementSerivce: CacheManagementService,
    private dialog: MatDialog,
    private snackBar: MatSnackBar,
  ) { }

  ngOnInit(): void {
    this.fetchCacheDetails();
  }

  fetchCacheDetails() {
    this.isLoading = true;
    this.cacheManagementSerivce.getCarrierCache().subscribe({
      next: (response) => {
        this.cacheTableSource = new MatTableDataSource<IDBCacheRecord>(response);
        this.cacheTableSource.sort = this.sort;
        this.cacheTableSource.paginator = this.paginator;
        this.isLoading = false;
      },
      error: (error) => {
        console.log(`Error: ${error}`);
        this.isLoading = false;
      }
    });
  }

  applyFilter(event: Event) {
    this.filterValue = (event.target as HTMLInputElement).value;
    
    this.cacheTableSource.filter = this.filterValue.trim().toLowerCase();
  }

  onCheckboxClick(event: Event) {
    event.preventDefault();
  }

  onRowClick(dataRow: IDBCacheRecord) {
    if (dataRow.IsChecked !== undefined) {
      dataRow.IsChecked = !dataRow.IsChecked;
    }
    else {
      dataRow.IsChecked = true;
    }

    if (dataRow.IsChecked === true) {
      this.recordsToClear.push(dataRow);
    }
    else if (dataRow.IsChecked === false && this.recordsToClear.find(x => x === dataRow) !== undefined) {
      this.recordsToClear = this.recordsToClear.filter(f => f !== dataRow);
    }
  }

  openClearCarriersDialog() {
    if (this.recordsToClear.length > 0) {
      const dialogConfig = new MatDialogConfig();
      dialogConfig.disableClose = false;
      dialogConfig.data = { dataRows: this.recordsToClear };

      const dialogRef = this.dialog.open(CacheClearCarriersDialogComponent, dialogConfig);

      dialogRef.afterClosed().subscribe((response: any) => {
        if (typeof response !== 'undefined') {
          console.log('Dialog Closed with data');
        }
      });
    }
    else {
      this.snackBar.open(`Please select a site(s) to clear.`, 'Dismiss', { duration: 2500 });
    }
  }
}
