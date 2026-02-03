import { AfterViewInit, ChangeDetectorRef, Component, OnInit, ViewChild } from '@angular/core';
import { MatDialog, MatDialogConfig } from "@angular/material/dialog";
import { MatSort } from '@angular/material/sort';
import { MatTableDataSource } from '@angular/material/table';
import { MatSnackBar } from '@angular/material/snack-bar';
import { isEmpty, trim } from 'lodash';
import { IConnectBaseMappingImport, IConnectBaseMappingList, IConnectBaseProducts, IConnectBaseVendors, ISaveDetails } from '../models/connect-base-mapping-list-model';
import { ConnectBaseMappingService } from '../connect-base-mapping.service';
import { ConnectBaseMappingDetailsDialogComponent } from '../connect-base-mapping-edit/connect-base-mapping-edit-dialog.component';
import { ConnectBaseMappingEditModel, ConnectBaseVendorEditModel , ConnectBaseProductEditModel} from '../models/connect-base-mapping-edit-model';
import { PageEvent } from '@angular/material/paginator';
import { ConnectBaseVendorEditComponent } from '../connect-base-vendor-edit/connect-base-vendor-edit.component';
import { ConnectBaseProductEditDialogComponent } from '../connect-base-product-edit/connect-base-product-edit-dialog.component';
import { utils, writeFileXLSX } from 'xlsx';
import * as XLSX from 'xlsx';

@Component({
    selector: 'connect-base-mapping-list',
    templateUrl: './connect-base-mapping-list.component.html',
    styleUrls: ['./connect-base-mapping-list.component.css', '../../../app-granite.component.css'],
    standalone: false
})
export class ConnectBaseMappingListComponent implements AfterViewInit,OnInit {
  public isLoading = true;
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
  allConnectBaseVendorList: IConnectBaseVendors[] = [];
  dataSourceForConnectBaseMapping!: MatTableDataSource<IConnectBaseMappingList>;
  currentPage!: MatTableDataSource<IConnectBaseMappingList>;
  currentDisplay!: MatTableDataSource<IConnectBaseMappingList>;
  connectBaseProductsMapping!: MatTableDataSource<IConnectBaseProducts>;
  dataConnectBaseProducts: IConnectBaseProducts[] = [];
  connectBaseVendors!: MatTableDataSource<IConnectBaseVendors>;
  currentConnectBaseVendors!: MatTableDataSource<IConnectBaseVendors>;
  displayedColumns: string[] = ['providerName', 'productName', 'graniteProvider', 'graniteProductGroup', 'graniteAccessType', 'ebondedCarrier', 'mappingInactiveDate', 'providerInactiveDate', 'productInactiveDate'];
  displayedProductColumns: string[] = ['connectBaseProductName', 'graniteProductGroup', 'graniteAccessType', 'inactiveDate'];
  displayedVendorColumns: string[] = ['providerName', 'graniteProvider', 'inactiveDate'];
  filterValue = "";
  fileName: string | null = null;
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

    exportConnectBaseMappingToExcel() {

    var columnsToExport = this.allConnectBaseMappingList.map(
      ({
        providerMappingID,
        providerName,
        productName,
        productTech,
        graniteProvider,
        graniteProductGroup,
        graniteAccessType,
        customProducts,
        ebondedCarrier,
        providerInactiveDate,
        mappingInactiveDate,
        productInactiveDate,
        notes,
        updatedBy,
        updatedDate
      }) => ({
        ProviderMappingID: providerMappingID,
        ProviderName: providerName,
        ProductName: productName,
        ProductTech: productTech,
        GraniteProvider: graniteProvider,
        GraniteProductGroup: graniteProductGroup,
        GraniteAccessType: graniteAccessType,
        CustomProducts: customProducts,        
        ProviderInActiveDate: providerInactiveDate,
        MappingInActiveDate: mappingInactiveDate,
        ProductInActiveDate: productInactiveDate,
        EbondedCarrier: ebondedCarrier,        
        Notes: notes,
        UpdatedBy: updatedBy,
        UpdatedDate: updatedDate
      })
    );

    this.exportFile(columnsToExport);
  }  


  exportFile(recordsToExport: any[], exportFileName = 'ConnectBaseMapping.xlsx') {

    var ws = utils.json_to_sheet(recordsToExport);
    var colIndex = utils.decode_col("L");

    if (!ws["!cols"]) ws["!cols"] = [];
    if (!ws["!cols"][colIndex]) ws["!cols"][colIndex] = { wch: 8 };
    if (ws['!cols'][colIndex]) {
      ws['!cols'][colIndex].wpx = 0;
      ws['!cols'][colIndex].width = 0;
      ws['!cols'][colIndex].hidden = true;
    }
    
    else console.log('not hiding');
    var wb = utils.book_new();
    utils.book_append_sheet(wb, ws, "ConnectBaseMapping");       
    writeFileXLSX(wb, exportFileName);  
  }

    exportConnectBaseVendorsToExcel() {
    var ws = utils.json_to_sheet(this.allConnectBaseVendorList);
    var wb = utils.book_new();
    utils.book_append_sheet(wb, ws, "ConnectBaseVendors");
    writeFileXLSX(wb, "ConnectBaseVendors.xlsx");
  }    

  openFileDialog() {
    const fileInput: HTMLElement = document.getElementById('excelFileInput') as HTMLElement;
    fileInput.click();
  }
  
  onFileChange(evt: any) {
    const target: DataTransfer = <DataTransfer>(evt.target);

    if (target.files.length !== 1) {
       (evt.target as HTMLInputElement).value = '';
      throw new Error('Cannot upload multiple files');
    }
    else if (target.files[0].name.indexOf('.xlsx', 0) <= 0) {
      this.snackBar.open('ERROR: Only .xlsx files are allowed.', 'Dismiss');
      (evt.target as HTMLInputElement).value = '';
      return;
    }

    const reader: FileReader = new FileReader();
    reader.onload = (e: any) => {
      const bstr: string = e.target.result;
      const wb: XLSX.WorkBook = XLSX.read(bstr, { type: 'binary', cellDates: true });
      const wsname: string = wb.SheetNames[0];
      const ws: XLSX.WorkSheet = wb.Sheets[wsname];
      const data = <any[]>(XLSX.utils.sheet_to_json(ws));    
      this.fileName = target.files[0].name;
      var parsedData  = data.map(row => {
        const convertedRow: any = {};
        for (const key in row) {
          if (row.hasOwnProperty(key)) {
            const cellValue = row[key];
            convertedRow[key] = cellValue;
          }
        }
        return convertedRow;
      });

      (evt.target as HTMLInputElement).value = '';
      this.importConnectBaseMapping(parsedData);     
    };

    reader.readAsArrayBuffer(target.files[0]);
    
  }
  
  importConnectBaseMapping(data: any[]) {

    this.snackBar.open('Uploading Excel file... Please wait.', 'Dismiss');

    this.connectBaseMappingService.importConnectBaseMapping(data).subscribe(
      data => {
        var resultSet: IConnectBaseMappingImport[] = [];
        resultSet = data;

        var columnsToExport = resultSet.map(
          ({
            providerMappingID,
            providerName,
            productName,
            productTech,
            graniteProvider,
            graniteProductGroup,
            graniteAccessType,
            customProducts,
            ebondedCarrier,
            providerInactiveDate,
            mappingInactiveDate,
            productInactiveDate,
            notes,
            result
          }) => ({
            ProviderMappingID: providerMappingID,
            ProviderName: providerName,
            ProductName: productName,
            ProductTech: productTech,
            GraniteProvider: graniteProvider,
            GraniteProductGroup: graniteProductGroup,
            GraniteAccessType: graniteAccessType,
            CustomProducts: customProducts,
            ProviderInActiveDate: providerInactiveDate,
            MappingInActiveDate: mappingInactiveDate,
            ProductInActiveDate: productInactiveDate,
            EbondedCarrier: ebondedCarrier,
            Notes: notes,
            Result: result
          })
        );

        var hasErrors = resultSet.some(item => item.isSuccessful == false);

        if(hasErrors) {
           this.snackBar.open("Some mappings failed to update. Please check the 'Result' column in the exported excel for details.", 'Dismiss');
        } else{
          this.snackBar.open('Mappings updated successfully from Excel file.', 'Dismiss');
        }
        
        this.exportFile(columnsToExport, this.fileName?.replace('.xlsx','') + '-ImportResult.xlsx');
        this.fetchMappingDetails();
      }
    );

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
        this.reapplyFilter("ConnectBaseMapping");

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
        this.allConnectBaseVendorList = data;
        this.connectBaseVendors = new MatTableDataSource<IConnectBaseVendors>(data);
        this.currentConnectBaseVendors = new MatTableDataSource<IConnectBaseVendors>(data);
        this.currentConnectBaseVendors.data = this.currentConnectBaseVendors.data.slice(0, this.vendorPageSize);
        this.vendorPageLength = this.connectBaseVendors.data.length;
        this.reapplyFilter("ConnectBaseVendor");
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
    dialogConfig.disableClose = false;
    dialogConfig.autoFocus = false;
    dialogConfig.minWidth = dialogConfig.width = "1200px";
    dataRow.inactiveDate = dataRow.mappingInactiveDate;
    dialogConfig.data = {
      dataRow: dataRow,
      editMapping : editMapping,
      providerNames: this.connectBaseVendors.data.filter(item => trim(item.inactiveDate) == ''), 
      readOnly: this.hasInactiveDate(dataRow as IConnectBaseMappingList),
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

  openProductDetailsDialog(
    dataRow: IConnectBaseProducts,
    editProduct: boolean
  ) {
    const dialogConfig = new MatDialogConfig();
    dialogConfig.disableClose = false;
    dialogConfig.autoFocus = false;
    dialogConfig.minWidth = dialogConfig.width = "1200px";
    dialogConfig.data = {
      dataRow: dataRow,
      editProduct: editProduct,
    };

    const dialogRef = this.dialog.open(ConnectBaseProductEditDialogComponent,dialogConfig);

    dialogRef
      .afterClosed()
      .subscribe((response: ConnectBaseProductEditModel): void => {
        if (typeof response !== 'undefined') {
          const savedDetails =
            response.mappingDetailsFormData as ConnectBaseProductEditModel;

          savedDetails.editProduct = editProduct;
          savedDetails.productCombinationID = !isEmpty(savedDetails.productCombinationID) ? savedDetails.productCombinationID : "0";

          this.connectBaseMappingService
            .saveConnectBaseProductDetails(savedDetails)
            .subscribe((saveResponse: ISaveDetails) => {
              if (saveResponse === null || saveResponse?.isSuccessful == false) 
                {
                this.snackBar.open('ERROR: ' + saveResponse?.errorMessage,'Dismiss');
                console.log('saveConnectBaseProductDetails failed with error - ',response);
                return;
                } else {
                this.snackBar.open(`Connect Base Product updated. Page will be refreshed.`,"Dismiss");
                this.fetchMappingDetails();
                }
        });
        }
      });
  }

  hasInactiveDate(record: IConnectBaseMappingList): Boolean {
    return (!isEmpty(record.providerInactiveDate) || !isEmpty(record.productInactiveDate));
  }

  reapplyFilter(pageToFilter: string) {
    const event = new Event("input", {
      bubbles: true,
      cancelable: true,
    });

    if (pageToFilter == "ConnectBaseMapping") {
      const inputElement = document.getElementById("filterInput") as HTMLInputElement;
      const inputValue = this.filterValue?.trim()?.toLowerCase();

      if (inputValue !== null && inputValue !== "") {
        inputElement.value = inputValue;
        inputElement.dispatchEvent(event);
        this.applyFilter(event);
      }
    } else if (pageToFilter == "ConnectBaseVendor") {
      const vendorInputElement = document.getElementById("vendorFilter") as HTMLInputElement;
      const inputValue = this.vendorFilterValue?.trim()?.toLowerCase();

      if (inputValue !== null && inputValue !== "") {
        vendorInputElement.value = inputValue;
        vendorInputElement.dispatchEvent(event);
        this.applyVendorFilter(event);
      }      
    }
  }
}
