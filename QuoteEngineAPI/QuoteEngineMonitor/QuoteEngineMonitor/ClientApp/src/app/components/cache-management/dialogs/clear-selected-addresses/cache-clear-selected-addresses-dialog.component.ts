import { Component, Inject } from '@angular/core';
import { MAT_LEGACY_DIALOG_DATA as MAT_DIALOG_DATA, MatLegacyDialogRef as MatDialogRef } from '@angular/material/legacy-dialog';
import { IDialogClearCache, IDBCacheRecord } from '../../models/cache-models';
import { MatLegacySnackBar as MatSnackBar } from '@angular/material/legacy-snack-bar';
import { CacheManagementService } from '../../cache-management-service.service';

@Component({
  selector: 'cache-clear-selected-addresses-dialog',
  templateUrl: './cache-clear-selected-addresses-dialog.component.html',
  styleUrls: ['./cache-clear-selected-addresses-dialog.component.css', '../../../../app-granite.component.css'],
})
export class CacheClearSelectedAddressesDialogComponent {
  carriers: IDialogClearCache[] = [];
  dbRecords: IDBCacheRecord[] = [];
  constructor(
    private readonly dialogRef: MatDialogRef<IDBCacheRecord>,
    private snackBar: MatSnackBar,
    private cacheManagementSerivce: CacheManagementService,
    @Inject(MAT_DIALOG_DATA) public data: Record<string, unknown>
  )
  {
    this.dbRecords = data.dataRows as IDBCacheRecord[];
    
    this.dbRecords.forEach((record: IDBCacheRecord) => {
      const recordCarriers = record.API.split(",").map(item => item.trim());
      recordCarriers.forEach((carrier: string) => {
        if (this.carriers.find((v) => v.Carrier === carrier) === undefined) {
          const recordToAdd: IDialogClearCache = {
            Carrier: carrier,
            IsChecked: false
          }
          this.carriers.push(recordToAdd);
        }
      });

      this.carriers.sort((a, b) => a.Carrier.localeCompare(b.Carrier, undefined, { sensitivity: "base" }));
    });
  }

  onDeleteCaching(): void {
    if (this.carriers.every(v => v.IsChecked === false)) {
      this.snackBar.open(`Please select a carrier(s) to clear.`, 'Dismiss', { duration: 2500 });
    }
    else {
      //this.dialogRef.close();
      var purgeRecords: IDBCacheRecord[] = [];
      purgeRecords = this.dbRecords.filter((v) => this.carriers.find((x: IDialogClearCache) => x.IsChecked === true && v.API?.includes(x.Carrier)));
      
      purgeRecords.forEach((v) => {
        this.carriers.forEach((x: IDialogClearCache) => {
          if (!x.IsChecked && v.API.includes(x.Carrier)) {
            const apis = v.API.split(',').map(api => api.trim());
            v.API = apis.filter(api => api !== x.Carrier).join(', ');
          }
        });
      });

      console.log(purgeRecords);

      this.cacheManagementSerivce
        .clearSelectedAddresses(purgeRecords)
        .subscribe((saveResponse: boolean) => {
          if (saveResponse === null || saveResponse === false) {
            this.snackBar.open('Update Cache failed with error', 'Dismiss');
            console.log('Update Cache failed with error');
          } else {
            this.snackBar.open(`Cache Updated.`, 'Dismiss');
            this.dialogRef.close(true);
          }
        });
    }
  }

  close(): void {
    this.dialogRef.close();
  }
}
