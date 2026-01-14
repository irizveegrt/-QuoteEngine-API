import {
  AfterViewInit,
  ChangeDetectorRef,
  Component,
  OnInit,
  ViewChild,
} from '@angular/core';
import { MatSort } from '@angular/material/sort';
import { MatLegacyTableDataSource as MatTableDataSource } from '@angular/material/legacy-table';
import { MatLegacySnackBar as MatSnackBar } from '@angular/material/legacy-snack-bar';
import { MatLegacyPaginator as MatPaginator } from '@angular/material/legacy-paginator';
import { EbondedCarriersMappingService } from '../ebonded-carriers-mapping.service';
import { IEbondedCarriersMappingList } from '../models/ebonded-carriers-mapping-list-model';

@Component({
  selector: 'ebonded-carriers-mapping-list',
  templateUrl: './ebonded-carriers-mapping-list.component.html',
  styleUrls: [
    './ebonded-carriers-mapping-list.component.css',
    '../../../app-granite.component.css',
  ],
})
export class EbondedCarriersMappingListComponent
  implements AfterViewInit, OnInit
{
  public isLoading = true;

  constructor(
    private ebondedCarrierMappingService: EbondedCarriersMappingService,
    private snackBar: MatSnackBar,
    private readonly changeDetectorRef: ChangeDetectorRef
  ) {}

  @ViewChild(MatSort) sort!: MatSort;
  @ViewChild(MatPaginator) paginator!: MatPaginator;

  allEbondedCarriersMappingList: IEbondedCarriersMappingList[] = [];
  dataSourceForConnectBaseMapping!: MatTableDataSource<IEbondedCarriersMappingList>;

  displayedColumns: string[] = [
    'ebondedCarrierMappingID',
    'carrierName',
    'isEnabled',
    'lastUpdate'
  ];

  filterValue = '';
  vendorFilterValue = '';

  ngOnInit() {
    this.fetchCarrierDetails();
  }

  ngAfterContentChecked(): void {
    this.changeDetectorRef.detectChanges();
  }

  ngAfterViewInit() {}

  fetchCarrierDetails() {
    this.isLoading = true;
    this.ebondedCarrierMappingService
      .getAllEbondedCarriersMappingList()
      .subscribe(
        (data: IEbondedCarriersMappingList[]) => {
          this.dataSourceForConnectBaseMapping =
            new MatTableDataSource<IEbondedCarriersMappingList>(data);
          this.dataSourceForConnectBaseMapping.sort = this.sort;
          this.dataSourceForConnectBaseMapping.paginator = this.paginator;
          this.isLoading = false;
          this.changeDetectorRef.detectChanges();
        },
        (error: any) => {
          this.isLoading = false;
          console.log(
            'ebondedCarrierMappingService.getAllEbondedCarriersMappingList failed',
            error
          );
          this.changeDetectorRef.detectChanges();
        }
      );
  }

  saveCarrierDetails() {
    this.isLoading = true;
    console.log(this.dataSourceForConnectBaseMapping.data);
    this.ebondedCarrierMappingService
      .saveCarrierDetails(this.dataSourceForConnectBaseMapping.data)
      .subscribe(
        (saveResponse) => {
          this.isLoading = false;
          if (saveResponse == null || saveResponse == false) {
            this.snackBar.open(
              'ERROR: Saving Ebonded Carrier Details',
              'Dismiss'
            );
            console.log(
              'saveCarrierDetails failed with error - ',
              saveResponse
            );
            return;
          } else {
            this.snackBar.open(
              `Ebonded Carrier Details - Updated Successfully. Page will be refreshed.`,
              'Dismiss'
            );
            this.fetchCarrierDetails();
            this.changeDetectorRef.detectChanges();
          }
        },
        (error: any) => {
          this.isLoading = false;
          console.log('ebondedCarrierMappingService.saveMapping failed', error);
          this.changeDetectorRef.detectChanges();
        }
      );
  }

  onRowClick(dataRow: IEbondedCarriersMappingList): void {
    dataRow.isEnabled = !dataRow.isEnabled;

    const index = this.dataSourceForConnectBaseMapping.data.findIndex(
      (item) => item.ebondedCarrierMappingID === dataRow.ebondedCarrierMappingID
    );
    if (index !== -1) {
      const updatedRow = {
        ...this.dataSourceForConnectBaseMapping.data[index],
        isEnabled: dataRow.isEnabled,
      };
      this.dataSourceForConnectBaseMapping.data[index] = updatedRow;
      this.dataSourceForConnectBaseMapping.data = [
        ...this.dataSourceForConnectBaseMapping.data,
      ];
    }
  }
}
