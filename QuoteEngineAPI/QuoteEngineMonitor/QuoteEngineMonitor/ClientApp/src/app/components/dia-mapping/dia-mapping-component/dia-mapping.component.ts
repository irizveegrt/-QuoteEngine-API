import { Component, OnInit, AfterViewInit, ViewChild } from '@angular/core';
import { DiaMappingService } from '../dia-mapping.service';
import { GraniteNetMappingModel, IDIAGraniteNetMapping, SaveDetails } from '../dia-mapping-model';
import { MatTableDataSource } from '@angular/material/table';
import { MatSort } from '@angular/material/sort';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { MatDialog, MatDialogConfig } from "@angular/material/dialog";
import { EditNetworkStatusComponent } from '../edit-network-status/edit-network-status.component';
import { MatSnackBar } from '@angular/material/snack-bar';

@Component({
  selector: 'dia-mapping',
  templateUrl: './dia-mapping.component.html',
  styleUrl: './dia-mapping.component.css',
  standalone: false
})
export class DiaMappingComponent implements OnInit {
  constructor(
    private diaMappingService: DiaMappingService,
    private dialog: MatDialog,
    private _snackBar: MatSnackBar
  ) { }

  isLoading = false;
  @ViewChild(MatSort) sort!: MatSort;
  @ViewChild(MatPaginator) paginator!: MatPaginator;

  granteNetworkDataSource: IDIAGraniteNetMapping[] = [];
  granteNetworkTableSource!: MatTableDataSource<IDIAGraniteNetMapping>;
  displayedColumns: string[] = ['providerName', 'standardizedName', 'productType', 'networkStatus', 'isActive'];
  filterValue = "";

  ngOnInit() {
    this.loadData();
  }

  loadData() {
    this.isLoading = true;
    this.filterValue = "";
    this.diaMappingService.getDIAGraniteNetworkMappingList().subscribe(
      data => {
        this.granteNetworkDataSource = data;
        this.granteNetworkTableSource = new MatTableDataSource<IDIAGraniteNetMapping>(this.granteNetworkDataSource);
        this.granteNetworkTableSource.sort = this.sort;
        this.granteNetworkTableSource.paginator = this.paginator;
        this.isLoading = false;
      },
      error => {
        console.log(error);
        this.isLoading = false;
      }
    );
  }

  applyFilter(event: Event) {
    this.filterValue = (event.target as HTMLInputElement).value as string;

    if (this.filterValue !== null && this.filterValue !== undefined) {
      this.granteNetworkTableSource.filter = this.filterValue.trim().toLowerCase();
    }
  }

  openGraniteNetworkStatusDialog(dataRow: IDIAGraniteNetMapping | null = null) {
    if (dataRow === null) {
      dataRow = {
        productType: "DIA",
        providerName: "",
        standardizedName: "",
        id: 0,
        networkStatus: "No",
        isActive: true
      };
    }
    const dialogConfig = new MatDialogConfig();
    dialogConfig.disableClose = false;
    dialogConfig.autoFocus = false;
    dialogConfig.minWidth = dialogConfig.width = "30vw";
    dialogConfig.data = {
      dataRow: dataRow
    }

    const dialogRef = this.dialog.open(EditNetworkStatusComponent, dialogConfig);

    dialogRef.afterClosed().subscribe((response: GraniteNetMappingModel) => {
      if (typeof response !== 'undefined') {
        const toSaveDetails = response.saveData as GraniteNetMappingModel;
        this.isLoading = true;
        this.diaMappingService
          .saveDIAGraniteNetworkMapping(toSaveDetails)
          .subscribe((responseDetails: SaveDetails) => {
            if (responseDetails.IsSuccessful === false) {
              this._snackBar.open("Save failed, please try again or contact support", "Close", {
                duration: 3000
              });
              this.isLoading = false;
            }
            else {
              this._snackBar.open("Saved successfully, refreshing", "Close", {
                duration: 3000
              });
              this.loadData();
            }
          });
      }
    });
  }
}
