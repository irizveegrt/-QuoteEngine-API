import { Component, OnInit } from '@angular/core';
import { CacheManagementService } from '../cache-management-service.service';
import { MatTableDataSource } from '@angular/material/table';
import { IDBCacheRecord } from '../models/cache-models';

@Component({
  selector: 'app-cache-management',
  templateUrl: './cache-management.component.html',
  styleUrls: ['./cache-management.component.css']
})
export class CacheManagementComponent implements OnInit {

  cacheTableSource!: MatTableDataSource<IDBCacheRecord>;
  displayedColumns: string[] = ['Address1', 'City', 'State', 'ZipCode', 'API'];
  isLoading = false;

  constructor(private cacheManagementSerivce: CacheManagementService) { }

  ngOnInit(): void {
    this.fetchCacheDetails();
  }

  fetchCacheDetails() {
    this.isLoading = true;
    this.cacheManagementSerivce.getCarrierCache().subscribe({
      next: (response) => {
        console.log(response);
        this.cacheTableSource = new MatTableDataSource<IDBCacheRecord>(response);
        this.isLoading = false;
      },
      error: (error) => {
        console.log(`Error: ${error}`);
        this.isLoading = false;
      }
    });
  }
}
