import { Component, OnInit, ViewChild } from '@angular/core';
import { CacheManagementService } from '../cache-management-service.service';
import { MatTableDataSource } from '@angular/material/table';
import { IDBCacheRecord } from '../models/cache-models';
import { MatSort } from '@angular/material/sort';

@Component({
  selector: 'app-cache-management',
  templateUrl: './cache-management.component.html',
  styleUrls: ['./cache-management.component.css']
})
export class CacheManagementComponent implements OnInit {

  cacheTableSource!: MatTableDataSource<IDBCacheRecord>;
  displayedColumns: string[] = ['Address1', 'City', 'State', 'ZipCode', 'API'];
  isLoading = false;
  filterValue = "";

  @ViewChild(MatSort) sort!: MatSort;

  constructor(private cacheManagementSerivce: CacheManagementService) { }

  ngOnInit(): void {
    this.fetchCacheDetails();
  }

  fetchCacheDetails() {
    this.isLoading = true;
    this.cacheManagementSerivce.getCarrierCache().subscribe({
      next: (response) => {
        this.cacheTableSource = new MatTableDataSource<IDBCacheRecord>(response);
        this.cacheTableSource.sort = this.sort;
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
    if (this.filterValue === "" || this.filterValue === null || this.filterValue === undefined) {
      console.log("Empty filter value, reset...");
      //this.calculateVendorMappingPage();
    }
    /*else {
      this.currentPage.data = this.dataSourceForConnectBaseMapping.data;
    }*/

    this.cacheTableSource.filter = this.filterValue.trim().toLowerCase();
  }
}
