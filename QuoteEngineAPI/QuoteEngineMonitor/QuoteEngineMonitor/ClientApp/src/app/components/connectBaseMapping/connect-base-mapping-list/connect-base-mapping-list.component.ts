import { AfterViewInit, ChangeDetectorRef, Component, OnInit, ViewChild } from '@angular/core';
import { MatDialog, MatDialogConfig } from "@angular/material/dialog";
import { MatSort } from '@angular/material/sort';
import { MatTableDataSource } from '@angular/material/table';
import { MatSnackBar } from '@angular/material/snack-bar';
import { IConnectBaseMappingList, IConnectBaseProducts, IConnectBaseVendors, ISaveDetails } from '../models/connect-base-mapping-list-model';
import { ConnectBaseMappingService } from '../connect-base-mapping.service';
import { ConnectBaseMappingDetailsDialogComponent } from '../connect-base-mapping-edit/connect-base-mapping-edit-dialog.component';
import { ConnectBaseMappingEditModel, ConnectBaseVendorEditModel } from '../models/connect-base-mapping-edit-model';
import { PageEvent } from '@angular/material/paginator';
import { ConnectBaseVendorEditComponent } from '../connect-base-vendor-edit/connect-base-vendor-edit.component';
import { isEmpty, trim } from 'lodash';

@Component({
  selector: 'connect-base-mapping-list',
  templateUrl: './connect-base-mapping-list.component.html',
  styleUrls: ['./connect-base-mapping-list.component.css', '../../../app-granite.component.css']  
})
export class ConnectBaseMappingListComponent implements AfterViewInit,OnInit {
  public isLoading = false;
  vendorProductMappingPageLength = 0;
  vendorProductMappingPageSize = 250;
  vendorProductMappingCurrentPageNumber = 0;

  vendorPageLength = 0;
  vendorPageSize = 250;
  vendorCurrentPageNumber = 0;
  constructor(
    private connectBaseMappingService: ConnectBaseMappingService, 
    private dialog: MatDialog,
    private snackBar: MatSnackBar,
    private readonly changeDetectorRef: ChangeDetectorRef
  )
  { }  

  @ViewChild(MatSort) sort!: MatSort; 

  allConnectBaseMappingList: IConnectBaseMappingList[] = [];
  dataSourceForConnectBaseMapping!: MatTableDataSource<IConnectBaseMappingList>;
  currentPage!: MatTableDataSource<IConnectBaseMappingList>;
  currentDisplay!: MatTableDataSource<IConnectBaseMappingList>;
  connectBaseProductsMapping!: MatTableDataSource<IConnectBaseProducts>;
  dataConnectBaseProducts: IConnectBaseProducts[] = [];
  connectBaseVendors!: MatTableDataSource<IConnectBaseVendors>;
  currentConnectBaseVendors!: MatTableDataSource<IConnectBaseVendors>;
  displayedColumns: string[] = ['providerName', 'productName', 'graniteProvider', 'graniteProductGroup', 'graniteAccessType', 'ebondedCarrier', 'inactiveDate'];
  displayedProductColumns: string[] = ['connectBaseProductName', 'graniteProductGroup', 'graniteAccessType', 'inactiveDate'];
  displayedVendorColumns: string[] = ['providerName', 'graniteProvider', 'inactiveDate'];
  filterValue = "";
  vendorFilterValue = "";

  ngOnInit() {
    this.fetchMappingDetails();
  } 

  ngAfterContentChecked(): void {
    this.changeDetectorRef.detectChanges();
  }


  ngAfterViewInit() {  }

  applyFilter(event: Event) {   
    this.filterValue = (event.target as HTMLInputElement).value;
    if (this.filterValue === "" || this.filterValue === null || this.filterValue === undefined) {
      console.log("Empty filter value, reset...");
      this.calculateVendorMappingPage();
    }
    else {
      this.currentPage.data = this.dataSourceForConnectBaseMapping.data;
    }

    this.currentPage.filter = this.filterValue.trim().toLowerCase();
  }

  applyVendorFilter(event: Event) {
    this.vendorFilterValue = (event.target as HTMLInputElement).value;   
    if (this.vendorFilterValue === "" || this.vendorFilterValue === null || this.vendorFilterValue === undefined) {
      console.log("Empty filter value, reset...");
      this.calculateVendorPage();
    }
    else {
      this.currentConnectBaseVendors.data = this.connectBaseVendors.data;
    }

    this.currentConnectBaseVendors.filter = this.vendorFilterValue.trim().toLowerCase();
  }

  fetchMappingDetails() {
    this.isLoading = true;
    this.dataSourceForConnectBaseMapping = new MatTableDataSource<IConnectBaseMappingList>();
    this.connectBaseMappingService.getAllConnectBaseMappingList().subscribe(
      data => {
        this.allConnectBaseMappingList = data;  
        this.dataSourceForConnectBaseMapping = new MatTableDataSource<IConnectBaseMappingList>(this.allConnectBaseMappingList);
        this.currentPage = new MatTableDataSource<IConnectBaseMappingList>(this.allConnectBaseMappingList);
        this.dataSourceForConnectBaseMapping.sort = this.sort;
        this.dataSourceForConnectBaseMapping.filter = this.filterValue.trim().toLowerCase();
        this.currentPage.sort = this.sort;
        this.currentPage.filter = this.filterValue.trim().toLowerCase();

        this.vendorProductMappingPageLength = this.dataSourceForConnectBaseMapping.data.length;
        this.currentPage.data = this.currentPage.data.slice(0, this.vendorProductMappingPageSize);       
        
        this.isLoading = false;        
        this.changeDetectorRef.detectChanges();
      },
      error => {
        this.isLoading = false;
        console.log("connectbasemapping-service.fetchMappingDetails failed", error);
        this.changeDetectorRef.detectChanges();
      }
    );

    this.connectBaseMappingService.getAllConnectBaseProductList().subscribe(
      data => {
        this.dataConnectBaseProducts = data;
        this.connectBaseProductsMapping = new MatTableDataSource<IConnectBaseProducts>(data);
        this.changeDetectorRef.detectChanges();
      }
    );

    this.connectBaseMappingService.getAllConnectBaseVendorList().subscribe(
      data => {
        this.connectBaseVendors = new MatTableDataSource<IConnectBaseVendors>(data);
        this.currentConnectBaseVendors = new MatTableDataSource<IConnectBaseVendors>(data);
        this.currentConnectBaseVendors.data = this.currentConnectBaseVendors.data.slice(0, this.vendorPageSize);
        this.vendorPageLength = this.connectBaseVendors.data.length;
        this.changeDetectorRef.detectChanges();
      }
    );
  } 

  onVendorProductMappingPageEvent = (event: PageEvent) => {
    this.vendorProductMappingPageSize = event.pageSize;
    this.vendorProductMappingCurrentPageNumber = event.pageIndex;
    this.calculateVendorMappingPage();
  }

  calculateVendorMappingPage = () => {
    var start = this.vendorProductMappingCurrentPageNumber * this.vendorProductMappingPageSize;
    if (this.vendorProductMappingCurrentPageNumber !== 0) {
      start++;
    }
    var end = this.vendorProductMappingCurrentPageNumber * this.vendorProductMappingPageSize + this.vendorProductMappingPageSize;
    this.currentPage.data = this.dataSourceForConnectBaseMapping.data.slice(start, end);
    this.changeDetectorRef.detectChanges();
  }

  onVendorPageEvent = (event: PageEvent) => {
    this.vendorPageSize = event.pageSize;
    this.vendorCurrentPageNumber = event.pageIndex;
    this.calculateVendorPage();
  }

  calculateVendorPage = () => {
    var start = this.vendorCurrentPageNumber * this.vendorPageSize;
    if (this.vendorCurrentPageNumber !== 0) {
      start++;
    }
    var end = this.vendorCurrentPageNumber * this.vendorPageSize + this.vendorPageSize;
    this.currentConnectBaseVendors.data = this.connectBaseVendors.data.slice(start, end);
    this.changeDetectorRef.detectChanges();
  }

  openMappingDetailsDialog(dataRow: IConnectBaseMappingList, editMapping: boolean ) {    
    const dialogConfig = new MatDialogConfig();
    dialogConfig.disableClose = false; dialogConfig.autoFocus = false; dialogConfig.minWidth = dialogConfig.width = "1200px";
    dialogConfig.data = {
      dataRow: dataRow,
      editMapping : editMapping,
      providerNames: this.connectBaseVendors.data.filter(item => trim(item.inactiveDate) == '')
    }    
    
    const dialogRef = this.dialog.open(ConnectBaseMappingDetailsDialogComponent, dialogConfig);

    dialogRef
      .afterClosed()
      .subscribe((response: ConnectBaseMappingEditModel): void => {
        if (typeof response !== 'undefined') {
          const savedDetails =
            response.mappingDetailsFormData as ConnectBaseMappingEditModel;

          savedDetails.editMapping = editMapping; 
          savedDetails.providerMappingID = !isEmpty(savedDetails.providerMappingID) ? savedDetails.providerMappingID : '0';

          this.connectBaseMappingService
            .saveConnectBaseMappingDetails(savedDetails)
            .subscribe((saveResponse: ISaveDetails) => {
              if (saveResponse === null || saveResponse?.isSuccessful == false) {
                this.snackBar.open('ERROR: ' + saveResponse?.errorMessage, 'Dismiss');
                console.log('SaveConnectBaseMapping failed with error - ', response);
                return;
              } else {
                this.snackBar.open(`Connect Base Mapping updated. Page will be refreshed.`, 'Dismiss');
                this.fetchMappingDetails();               
              }
            });
        }
      });
  }

  openVendorDetailsDialog(dataRow: IConnectBaseVendors, editVendor: boolean) {
    const dialogConfig = new MatDialogConfig();
    dialogConfig.disableClose = false; dialogConfig.autoFocus = false; dialogConfig.minWidth = dialogConfig.width = "1200px";
    dialogConfig.data = {
      dataRow: dataRow,
      editVendor : editVendor
    }
    const dialogRef = this.dialog.open(ConnectBaseVendorEditComponent, dialogConfig);

    dialogRef
      .afterClosed()
      .subscribe((response: ConnectBaseVendorEditModel): void => {
        if (typeof response !== 'undefined') {
          const savedDetails =
            response.vendorDetailsFormData as ConnectBaseVendorEditModel;

          savedDetails.providerMappingID = !isEmpty(savedDetails.providerMappingID) ? savedDetails.providerMappingID : '0';
          savedDetails.editVendor = editVendor;

          this.connectBaseMappingService
            .saveConnectBaseVendorDetails(savedDetails)
            .subscribe((saveResponse: ISaveDetails) => {
              if (saveResponse === null || saveResponse?.isSuccessful == false) {
                this.snackBar.open('ERROR: ' + saveResponse?.errorMessage, 'Dismiss');
                console.log('SaveConnectBaseVendor failed with error - ', response);
                return;
              } else {
                this.snackBar.open(`Connect Base Vendor updated. Page will be refreshed.`, 'Dismiss');
                this.fetchMappingDetails();
              }
            });
        }
      });
  }
}
