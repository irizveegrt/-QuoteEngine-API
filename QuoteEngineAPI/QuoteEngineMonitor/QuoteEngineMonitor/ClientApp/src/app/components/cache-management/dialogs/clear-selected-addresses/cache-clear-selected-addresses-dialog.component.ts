import { Component, Inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { IDialogClearCache, IDBCacheRecord } from '../../models/cache-models';
import { MatSnackBar } from '@angular/material/snack-bar';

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
      this.dialogRef.close();
    }
    console.log(this.carriers);
  }

  close(): void {
    this.dialogRef.close();
  }
}
