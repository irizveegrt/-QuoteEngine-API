import { Component, OnInit, ViewChild } from '@angular/core';
import { DiaMappingService } from '../dia-mapping.service';
import { GraniteNetMappingModel, IDIAGraniteNetMapping } from '../dia-mapping-model';
import { MatTableDataSource } from '@angular/material/table';
import { MatSort } from '@angular/material/sort';
import { MatPaginator } from '@angular/material/paginator';
import { MatDialog, MatDialogConfig } from "@angular/material/dialog";
import { EditNetworkStatusComponent } from '../edit-network-status/edit-network-status.component';

@Component({
  selector: 'dia-mapping',
  templateUrl: './dia-mapping.component.html',
  styleUrl: './dia-mapping.component.css',
  standalone: false
})
export class DiaMappingComponent implements OnInit {
  constructor(
    private diaMappingService: DiaMappingService,
    private dialog: MatDialog
  ) { }

  isLoading = false;
  @ViewChild(MatSort) sort!: MatSort;
  @ViewChild(MatPaginator) paginator!: MatPaginator;

  granteNetworkDataSource: IDIAGraniteNetMapping[] = [];
  granteNetworkTableSource!: MatTableDataSource<IDIAGraniteNetMapping>;
  displayedColumns: string[] = ['providerName', 'networkStatus'];

  ngOnInit() {
    this.isLoading = true;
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

  openGraniteNetworkStatusDialog(dataRow: IDIAGraniteNetMapping) {
    const dialogConfig = new MatDialogConfig();
    dialogConfig.disableClose = false;
    dialogConfig.autoFocus = false;
    dialogConfig.minWidth = dialogConfig.width = "25vw";
    console.log(dataRow);
    dialogConfig.data = {
      dataRow: dataRow
    }

    const dialogRef = this.dialog.open(EditNetworkStatusComponent, dialogConfig);

    dialogRef.afterClosed().subscribe((response: GraniteNetMappingModel) => {
      if (typeof response !== 'undefined') {
        const toSaveDetails = response.saveData as GraniteNetMappingModel;
        console.log(toSaveDetails);
        /*this.diaMappingService
          .saveDIAGraniteNetworkMapping(toSaveDetails)
          .subscribe((responseDetails) => {
            console.log(responseDetails);
          });*/
      }
    });
  }
}
