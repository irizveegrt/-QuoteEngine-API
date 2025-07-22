import { Component, OnInit, Inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { IDBCacheRecord } from '../models/cache-models';

@Component({
  selector: 'cache-clear-carriers-dialog',
  templateUrl: './cache-clear-carriers-dialog.component.html',
  styleUrls: ['./cache-clear-carriers-dialog.component.css', '../../../app-granite.component.css'],
})
export class CacheClearCarriersDialogComponent implements OnInit {
  carriers: string[] = [];
  dbRecord: IDBCacheRecord;
  calcHeight = 2;
  constructor(
    private readonly dialogRef: MatDialogRef<IDBCacheRecord>,
    @Inject(MAT_DIALOG_DATA) public data: Record<string, unknown>
  )
  {
    this.dbRecord = data.dataRow as IDBCacheRecord;
    this.carriers = this.dbRecord.API.split(",").map(item => item.trim());
    this.calcHeight = 4 * this.carriers.length;
  }

  ngOnInit() { }

  close(): void {
    this.dialogRef.close();
  }
}
