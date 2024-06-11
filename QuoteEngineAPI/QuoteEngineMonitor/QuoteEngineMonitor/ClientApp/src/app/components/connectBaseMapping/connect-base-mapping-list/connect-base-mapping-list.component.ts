import { AfterViewInit, ChangeDetectorRef, Component, OnInit, ViewChild } from '@angular/core';
import { MatDialog, MatDialogConfig } from "@angular/material/dialog";
import { MatSort } from '@angular/material/sort';
import { MatTableDataSource } from '@angular/material/table';
import { MatSnackBar } from '@angular/material/snack-bar';
import { IConnectBaseMappingList } from '../models/connect-base-mapping-list-model';
import { ConnectBaseMappingService } from '../connect-base-mapping.service';
import { ConnectBaseMappingDetailsDialogComponent } from '../connect-base-mapping-edit/connect-base-mapping-edit-dialog.component';
import { ConnectBaseMappingEditModel } from '../models/connect-base-mapping-edit-model';

@Component({
  selector: 'connect-base-mapping-list',
  templateUrl: './connect-base-mapping-list.component.html',
  styleUrls: ['./connect-base-mapping-list.component.css', '../../../app-granite.component.css']  
})
export class ConnectBaseMappingListComponent implements AfterViewInit,OnInit {

  constructor(private connectBaseMappingService: ConnectBaseMappingService, 
              private dialog: MatDialog, private snackBar: MatSnackBar, private readonly changeDetectorRef: ChangeDetectorRef) {  }  

  @ViewChild(MatSort) sort!: MatSort; 

  allConnectBaseMappingList: IConnectBaseMappingList[] = [];
  dataSourceForConnectBaseMapping!: MatTableDataSource<IConnectBaseMappingList>;
  displayedColumns:string[] =  ['providerName', 'productName', 'productTech', 'graniteProvider', 'graniteProductGroup', 'graniteAccessType', 'notes', 'inactiveDate'];
  filterValue = "";

  ngOnInit() {
    this.fetchMappingDetails();
  } 

  ngAfterContentChecked(): void {
    this.changeDetectorRef.detectChanges();
  }


  ngAfterViewInit() {  }

  applyFilter(event: Event) {
    this.filterValue = (event.target as HTMLInputElement).value;
    this.dataSourceForConnectBaseMapping.filter = this.filterValue.trim().toLowerCase();
  }

  fetchMappingDetails(){
    this.dataSourceForConnectBaseMapping = new MatTableDataSource<IConnectBaseMappingList>();
    this.connectBaseMappingService.getAllConnectBaseMappingList().subscribe(
      data => {
        this.allConnectBaseMappingList = data;  
        this.dataSourceForConnectBaseMapping = new MatTableDataSource<IConnectBaseMappingList>(this.allConnectBaseMappingList);
        this.dataSourceForConnectBaseMapping.sort = this.sort;
        this.dataSourceForConnectBaseMapping.filter = this.filterValue.trim().toLowerCase(); 
        this.changeDetectorRef.detectChanges();   
      },
      error => { console.log("connectbasemapping-service.fetchMappingDetails failed", error); }
    );  
  } 

  openMappingDetailsDialog(dataRow: IConnectBaseMappingList) {
    
    const dialogConfig = new MatDialogConfig();
    dialogConfig.disableClose = false; dialogConfig.autoFocus = false; dialogConfig.minWidth = dialogConfig.width = "1200px";
    dialogConfig.data = dataRow;
    const dialogRef = this.dialog.open(ConnectBaseMappingDetailsDialogComponent, dialogConfig);

    dialogRef
      .afterClosed()
      .subscribe((response: ConnectBaseMappingEditModel): void => {
        if (typeof response !== 'undefined') {
          const savedDetails =
            response.mappingDetailsFormData as ConnectBaseMappingEditModel;
          this.connectBaseMappingService
            .saveConnectBaseMappingDetails(savedDetails)
            .subscribe((response) => {
              if (response === null || response == false) {
                this.snackBar.open(`Save failed. Please try again.`, 'Dismiss');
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
}
