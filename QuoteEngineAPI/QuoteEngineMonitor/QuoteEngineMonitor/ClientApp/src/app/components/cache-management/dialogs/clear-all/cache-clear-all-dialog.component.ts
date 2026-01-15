import { Component } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';

@Component({
  selector: 'cache-clear-all-dialog',
  templateUrl: './cache-clear-all-dialog.component.html',
  styleUrls: ['./cache-clear-all-dialog.component.css', '../../../../app-granite.component.css'],
})
export class CacheClearAllDialogComponent {
  constructor(
    private readonly dialogRef: MatDialogRef<null>
  ) { }

  deleteCaching(): void {
    this.dialogRef.close('Delete');
  }

  cancel(): void {
    this.dialogRef.close('Cancel');
  }
}
