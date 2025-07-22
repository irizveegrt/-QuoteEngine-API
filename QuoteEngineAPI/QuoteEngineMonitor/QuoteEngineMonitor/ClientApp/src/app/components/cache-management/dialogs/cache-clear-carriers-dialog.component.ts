import { Component, OnInit, Inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { IClearCacheRecord, IDBCacheRecord } from '../models/cache-models';

@Component({
  selector: 'cache-clear-carriers-dialog',
  templateUrl: './cache-clear-carriers-dialog.component.html',
  styleUrls: ['./cache-clear-carriers-dialog.component.css', '../../../app-granite.component.css'],
})
export class CacheClearCarriersDialogComponent implements OnInit {
  carriers: IClearCacheRecord[] = [];
  dbRecords: IDBCacheRecord[] = [];
  constructor(
    private readonly dialogRef: MatDialogRef<IDBCacheRecord>,
    @Inject(MAT_DIALOG_DATA) public data: Record<string, unknown>
  )
  {
    this.dbRecords = data.dataRows as IDBCacheRecord[];
    
    this.dbRecords.forEach((record: IDBCacheRecord) => {
      const recordCarriers = record.API.split(",").map(item => item.trim());
      recordCarriers.forEach((carrier: string) => {
        if (this.carriers.find((v) => v.Carrier === carrier) === undefined) {
          const recordToAdd: IClearCacheRecord = {
            Carrier: carrier,
            IsChecked: false
          }
          this.carriers.push(recordToAdd);
        }
      })
    });
  }

  ngOnInit() { }

  onDeleteCaching(): void {
    console.log(this.carriers);
  }

  close(): void {
    this.dialogRef.close();
  }
}
