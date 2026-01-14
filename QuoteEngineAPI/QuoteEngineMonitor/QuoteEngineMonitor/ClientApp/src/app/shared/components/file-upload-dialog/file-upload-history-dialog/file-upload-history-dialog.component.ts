import { Component, OnInit, Inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';

import { Subject } from 'rxjs';

import { MAT_LEGACY_DIALOG_DATA as MAT_DIALOG_DATA, MatLegacyDialog as MatDialog, MatLegacyDialogConfig as MatDialogConfig, MatLegacyDialogRef as MatDialogRef } from "@angular/material/legacy-dialog";
import { MatLegacySnackBar as MatSnackBar } from '@angular/material/legacy-snack-bar';

import { FileUploadService } from '../../../services/file-upload.service';

import { FileUploadResultDialogComponent } from '../../../../shared/components/file-upload-dialog/file-upload-result-dialog/file-upload-result-dialog.component';

import { DataImportTypes } from '../../../models/constants';
import { KeyValuePair } from '../../../models/keyValuePair';
import { FileUploadHistoryDto } from '../../../models/fileUploadHistoryDto';
import { FileUploadDialogData } from '../../../models/fileUploadDialogData';
import { FileUploadResultDto } from '../../../models/fileUploadResultDto';

@Component({
  selector: 'file-upload-result-dialog',
  templateUrl: './file-upload-history-dialog.component.html',
  styleUrls: ['../../../../app-granite.component.css', './file-upload-history-dialog.component.css']
})

export class FileUploadHistoryDialogComponent implements OnInit { 
  constructor( private dialog: MatDialog, private dialogRef: MatDialogRef<FileUploadHistoryDialogComponent>, private fileUploadService: FileUploadService, private snackBar: MatSnackBar, private http: HttpClient, @Inject(MAT_DIALOG_DATA) public dialogData: FileUploadDialogData) {
    // Nope.
  }

  //#region Fields
  dialogTitle = "Upload: History";
  canInitializeDialog = new Subject<boolean>();
  public history: FileUploadHistoryDto[] = [];
  //#endregion

  ngOnInit(): void {
    const url = this.dialogData.importHistoryUrl +"/"+ DataImportTypes[this.dialogData.dataImportTypes[0]];

    this.fileUploadService.getUploadHistory(url).subscribe(
      data => { this.history = data;  this.dialogTitle += " ("+ this.history.length +")"; console.log("history", data); },
      error => { console.log("getUploadHistory error", error); this.showSnackbar("Failed to read upload history."); }
    );
  }
   
  //#region Utility Methods.
  showSnackbar(msg: string) { this.snackBar.open(msg, 'Dismiss', { verticalPosition: 'top', duration:(1000*6) }); }
  
  getFailedRecordsLink(dto: FileUploadHistoryDto): string {
    return dto.recordsFailed < 1? dto.recordsFailed.toString(): "<a class='granite-link'>&nbsp;"+dto.recordsFailed+"&nbsp;</a>";
  }
  //#endregion

  //#region Event hanlders.
  showImportDeatils(dto: FileUploadHistoryDto) {
    if (dto.recordsFailed) {
      const dialogConfig = new MatDialogConfig();

      dialogConfig.disableClose = dialogConfig.autoFocus = true; dialogConfig.width = "700px";
      dialogConfig.data = new KeyValuePair<FileUploadDialogData, FileUploadResultDto>(this.dialogData, new FileUploadResultDto(dto.fileId, dto.recordsUploaded, dto.recordsAccepted, dto.recordsFailed) );

      this.dialog.open(FileUploadResultDialogComponent, dialogConfig);
    }
  }

  downloadContractsFile(dto: FileUploadHistoryDto) {
    const url = this.dialogData.exportImportFileUrl + dto.fileId;

    this.fileUploadService.exportUploadFailedRecords(url).subscribe(
      data => {
        const a = document.createElement('a'), objectUrl = URL.createObjectURL(data);

        a.href = objectUrl; a.download = dto.fileName; a.click();

        URL.revokeObjectURL(objectUrl);
      },
      error => { console.log("this.downloadContractsFile", error); this.showSnackbar("Failed to export uploaded file."); }
    );
  }

  close() { this.dialogRef.close(); }
  //#endregion
}


