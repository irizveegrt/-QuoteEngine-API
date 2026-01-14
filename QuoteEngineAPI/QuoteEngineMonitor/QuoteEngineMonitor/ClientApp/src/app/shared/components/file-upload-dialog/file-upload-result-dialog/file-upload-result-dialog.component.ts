import { Component, OnInit, Inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';

import { MAT_LEGACY_DIALOG_DATA as MAT_DIALOG_DATA, MatLegacyDialogRef as MatDialogRef } from "@angular/material/legacy-dialog";
import { MatLegacySnackBar as MatSnackBar } from '@angular/material/legacy-snack-bar';

import { FileUploadService } from '../../../services/file-upload.service';

import { KeyValuePair } from '../../../models/keyValuePair';
import { FileUploadResultDto } from '../../../models/fileUploadResultDto';
import { FileUploadDialogData } from '../../../models/fileUploadDialogData';

@Component({
  selector: 'file-upload-result-dialog',
  templateUrl: './file-upload-result-dialog.component.html',
  styleUrls: ['../../../../app-granite.component.css', './file-upload-result-dialog.component.css']
})

export class FileUploadResultDialogComponent implements OnInit { 
  constructor( private dialogRef: MatDialogRef<FileUploadResultDialogComponent>, private fileUploadService: FileUploadService, private snackBar: MatSnackBar, private http: HttpClient, @Inject(MAT_DIALOG_DATA) public dialogData: KeyValuePair<FileUploadDialogData, FileUploadResultDto>) {
    // Nope.
  }

  //#region Fields
  dialogTitle = "Upload: Validation Failures";
  public failures: KeyValuePair<string, string>[] = [];
  //#endregion

  ngOnInit(): void {
    const url = this.dialogData.key.importFailureseUrl + this.dialogData.value.fileId;

    this.fileUploadService.getUploadFailures(url).subscribe(
      data => { this.failures = data; },
      error => { console.log("this.fileUploadService", error); this.showSnackbar("Failed to read upload failures."); }
    );
  }
   
  //#region Utility Methods.
  showSnackbar(msg: string) { this.snackBar.open(msg, 'Dismiss', { verticalPosition: 'top', duration:(1000*6) }); }

  //#endregion

  //#region Event hanlders.
  downloadImportFailedRecords() {
    const url = this.dialogData.key.exportImportFailuresUrl + this.dialogData.value.fileId;

    this.fileUploadService.exportUploadFailedRecords(url).subscribe(
      data => {
        const a = document.createElement('a'), objectUrl = URL.createObjectURL(data);

        a.href = objectUrl; a.download = "CMS_ImportFailures"; a.click();

        URL.revokeObjectURL(objectUrl);
      },
      error => { console.log("this.downloadImportFailedRecords", error); this.showSnackbar("Failed to export failed records."); }
    );
  }

  close() { this.dialogRef.close(); }
}


