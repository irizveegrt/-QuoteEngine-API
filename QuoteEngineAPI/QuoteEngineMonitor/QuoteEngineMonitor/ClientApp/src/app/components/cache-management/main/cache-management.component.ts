import { Component, OnInit, ViewChild } from '@angular/core';
import { CacheManagementService } from '../cache-management-service.service';
import { MatTableDataSource } from '@angular/material/table';
import { IDBCacheRecord } from '../models/cache-models';
import { MatSort } from '@angular/material/sort';
import { MatPaginator } from '@angular/material/paginator';
import { MatDialog, MatDialogConfig } from "@angular/material/dialog";
import { MatSnackBar } from '@angular/material/snack-bar';
import { CacheClearSelectedAddressesDialogComponent } from '../dialogs/clear-selected-addresses/cache-clear-selected-addresses-dialog.component';
import { MatSelectChange } from '@angular/material/select';
import { MatCheckboxChange } from '@angular/material/checkbox';
import { CacheClearAllDialogComponent } from '../dialogs/clear-all/cache-clear-all-dialog.component';

@Component({
  selector: 'app-cache-management',
  templateUrl: './cache-management.component.html',
  styleUrls: ['./cache-management.component.css']
})
export class CacheManagementComponent implements OnInit {

  rawSource: IDBCacheRecord[] = [];
  cacheTableSource!: MatTableDataSource<IDBCacheRecord>;
  checkUncheckAll = 'Check/Uncheck All';
  selectAll = true;
  availableStates: string[] = [this.checkUncheckAll];
  selectedStates: string[] = [this.checkUncheckAll];
  availableCarriers: string[] = [];
  selectedCarriers: string[] = [];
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
    this.recordsToClear = [];
    this.cacheManagementSerivce.getCarrierCache().subscribe({
      next: (response) => {
        this.rawSource = response;
        response.forEach((rec) => {
          if (this.availableStates.find(v => v === rec.State) === undefined) {
            this.availableStates.push(rec.State);
            this.selectedStates.push(rec.State);
          }
          const splitAPI = rec.API.split(",").map(item => item.trim());

          splitAPI.forEach((api) => {
            if (this.availableCarriers.find(v => v === api) === undefined) {
              this.availableCarriers.push(api);
              this.selectedCarriers.push(api);
            }
          });
        });

        response.sort((a, b) => a.State.localeCompare(b.State, undefined, { sensitivity: "base" }));
        this.availableStates.sort((a, b) => {
          if (a === this.checkUncheckAll || b === this.checkUncheckAll) {
            return 0;
          }
          else {
            return a.localeCompare(b, undefined, { sensitivity: "base" });
          }
        });
        this.selectedStates.sort((a, b) => a.localeCompare(b, undefined, { sensitivity: "base" }));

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

  onStateSelectionChange(event: MatSelectChange): void {
    //console.log(event);
    const priorSelectAll = this.selectAll;

    if (this.selectAll === true) {
      this.selectAll = false;
    }

    if (event.value.includes(this.checkUncheckAll)) {
      this.selectAll = true;
    }

    /*console.log(`Select All: ${this.selectAll}`);
    console.log(`Prior Select All: ${priorSelectAll}`);
    console.log('-------------------------------------------------------------');*/

    if (priorSelectAll === true && this.selectAll === false) {
      this.selectedStates = [];
    }

    //var filtered: IDBCacheRecord[] = []; 
    if (this.selectAll === true) {
      this.selectedStates = [this.checkUncheckAll, ...this.availableStates];
      //filtered = this.rawSource.filter((v) => this.selectedStates.find((x: string) => v.State === x) !== undefined && this.selectedCarriers.find((s: string) => v.API.includes(s)) !== undefined);
    }
    else {
      //filtered = this.rawSource.filter((v) => event.value.find((x: string) => v.State === x) !== undefined && this.selectedCarriers.find((s: string) => v.API.includes(s)) !== undefined);
    }

    const filtered = this.rawSource.filter((v) => this.selectedStates.find((x: string) => v.State === x) !== undefined && this.selectedCarriers.find((s: string) => v.API.includes(s)) !== undefined);
    this.cacheTableSource.data = filtered;
    this.cacheTableSource.filteredData = filtered;
    this.recordsToClear = [...this.cacheTableSource.data.filter((v) => v.IsChecked)];
  }

  onCarrierSelectionChange(event: MatSelectChange): void {
    const filtered = this.rawSource.filter((v) => event.value.find((x: string) => v.API.includes(x)) !== undefined && this.selectedStates.find((s: string) => s === v.State) !== undefined);
    this.cacheTableSource.data = filtered;
    this.cacheTableSource.filteredData = filtered;
    this.recordsToClear = [...this.cacheTableSource.data.filter((v) => v.IsChecked)];
  }

  onCheckboxClick(event: Event) {
    event.preventDefault();
  }

  onToggleAll(event: MatCheckboxChange) {
    this.recordsToClear = [];
    if (event.checked === true) {
      this.cacheTableSource.data.forEach((row) => row.IsChecked = true);
      this.recordsToClear.push(...this.cacheTableSource.filteredData);
    }
    else {
      this.cacheTableSource.data.forEach((row) => row.IsChecked = false);      
    }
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

  openClearAddressesDialog() {
    const dialogConfig = new MatDialogConfig();
    dialogConfig.disableClose = false;
    dialogConfig.minWidth = dialogConfig.width = "35rem";

    const dialogRef = this.dialog.open(CacheClearAllDialogComponent, dialogConfig);

    dialogRef.afterClosed().subscribe((response: string) => {
      if (typeof response !== 'undefined' && response === 'Delete') {
        this.snackBar.open(`Clearing all addresses...`, 'Dismiss', { duration: 1500 });
      }
    });
  }

  openClearCarriersDialog() {
    if (this.recordsToClear.length > 0) {
      const dialogConfig = new MatDialogConfig();
      dialogConfig.disableClose = false;
      dialogConfig.data = { dataRows: this.recordsToClear };

      const dialogRef = this.dialog.open(CacheClearSelectedAddressesDialogComponent, dialogConfig);

      dialogRef.afterClosed().subscribe((response: any) => {
        if (typeof response !== 'undefined' && response === true) {
          console.log('Dialog Closed with data');
          this.fetchCacheDetails();
        }
      });
    }
    else {
      this.snackBar.open(`Please select a site(s) to clear.`, 'Dismiss', { duration: 2500 });
    }
  }
}
