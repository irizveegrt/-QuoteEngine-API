import { Component, ElementRef, OnInit, Inject, NgZone, ViewChild} from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import { UntypedFormGroup, UntypedFormBuilder } from '@angular/forms';

import { Subject } from 'rxjs';

import { MAT_LEGACY_DIALOG_DATA as MAT_DIALOG_DATA, MatLegacyDialog as MatDialog, MatLegacyDialogConfig as MatDialogConfig, MatLegacyDialogRef as MatDialogRef } from "@angular/material/legacy-dialog";
import { MatLegacySnackBar as MatSnackBar } from '@angular/material/legacy-snack-bar';

import { ConfirmDialogModel, ConfirmDialogComponent } from '../../../shared/components/confirm-dialog/confirm-dialog.component';
import { FileUploadService } from '../../services/file-upload.service';

import { FileUploadResultDialogComponent } from '../../../shared/components/file-upload-dialog/file-upload-result-dialog/file-upload-result-dialog.component';
import { FileUploadHistoryDialogComponent } from '../../../shared/components/file-upload-dialog/file-upload-history-dialog/file-upload-history-dialog.component';

import { DataImportTypes } from "../../models/constants";
import { KeyValuePair } from '../../models/keyValuePair';
import { FileUploadResultDto } from '../../models/fileUploadResultDto';

import { BaseDto } from '../../models/baseDto';
import { FileDto } from '../../models/fileDto';
import { FileUploadDialogData } from '../../models/fileUploadDialogData';

@Component({
  selector: 'file-upload-dialog',
  templateUrl: './file-upload-dialog.component.html',
  styleUrls: ['../../../app-granite.component.css', './file-upload-dialog.component.css']
})

export class FileUploadDialogComponent implements OnInit { 
  constructor( private fb: UntypedFormBuilder, private router: Router, private dialog: MatDialog, private dialogRef: MatDialogRef<FileUploadDialogComponent>, private fileUploadService: FileUploadService, private ngZone: NgZone, private snackBar: MatSnackBar, private http: HttpClient, @Inject(MAT_DIALOG_DATA) public fileUploadData: FileUploadDialogData ) {
    this.formGroup = this.fb.group({
      fileName: [{ value: null }],
      isUpdate: [{ value: null }],
    });

    this.fileName?.setValue("");
    this.isUpdate?.setValue(false);

    this.canInitializeDialog.subscribe(() => {
        ngZone.run(() => {
          this.dialogTitle = this.importTypeTitle +" Upload";
        });
    });
  }

  //#region Fields
  @ViewChild('fileUpload', {static:false}) fileUpload: ElementRef | null = null;
  @ViewChild('selectFileButton', {static:false}) selectFileButton: ElementRef | null = null;

  dialogTitle = "Upload File";
  formGroup: UntypedFormGroup;
  fileDto: FileDto = new FileDto();
  file = new File([], "dummy");
  fileUploaded = false;

  canInitializeDialog = new Subject<boolean>();
  //#endregion

  ngOnInit(): void {
    this.canInitializeDialog.next(true);  
  }

  ngAfterViewInit() {
    setTimeout(() => { this.selectFileButton?.nativeElement.focus(); }, 400);
  }

  //#region Form attributes getters.
  get fileName() { return this.formGroup.get('fileName'); }
  get isUpdate() { return this.formGroup.get('isUpdate'); }
  //#endregion

  //#region Utility Methods.
  showSnackbar(msg: string) { this.snackBar.open(msg, 'Dismiss', { verticalPosition: 'top', duration:(1000*6) }); }

  validationErrors(dto: BaseDto) {
    let validation = "";
    if (dto.validation && dto.validation.length) {
        dto.validation.forEach((x) => { validation += (validation? "<br />": "") + x; });
        this.showSnackbar(validation);
     }

    return validation !== "" && validation.indexOf("File Uploaded Successfully") === -1;
  }

  get importTypeTitle() : string {
    let t = "";

    switch (this.fileUploadData.dataImportTypes[0]) {
      case DataImportTypes.ContractAdd: t = "Contract"; break;
      case DataImportTypes.CostItemUpdate:
      case DataImportTypes.CostItemAdd: t = "Cost Item"; break;
      case DataImportTypes.ProductAdd: t = "Product"; break;
    }

    return t;
  }

  get hasUpdateUpload() : boolean {
    return this.fileUploadData.dataImportTypes.length > 0 && DataImportTypes[this.fileUploadData.dataImportTypes[0]].toString().indexOf("Update") !== -1 ||
           this.fileUploadData.dataImportTypes.length > 1 && DataImportTypes[this.fileUploadData.dataImportTypes[1]].toString().indexOf("Update") !== -1;
  }

  sizeInKb(sizeInBytes: number): string { return Math.ceil(sizeInBytes / 1024) +' KB'; }

  processFile(file: File) {
    if (this.fileUploadData.acceptedFileTypes && this.fileUploadData.acceptedFileTypes.indexOf(file.type) === -1) {
      this.showSnackbar("Invalid File Type selected!"+ (this.fileUploadData.acceptedFilesText? " Allowed "+ this.fileUploadData.acceptedFilesText +" only. ": "")+"Ignoring file...");

      this.ngAfterViewInit();

      return;
    }

    this.fileUploaded = false; 
    this.file = file;
    this.formGroup.controls['fileName'].setValue((this.fileDto.name = this.file.name));
    this.fileDto.date = new Date(this.file.lastModified).toString();
    this.fileDto.size = this.file.size;
    this.fileDto.type = this.file.type;
  }

  isValidFile(): boolean {
    return !this.fileUploaded && this.fileDto.name && (!this.fileUploadData.isValidFile || this.fileUploadData.isValidFile(this.fileDto));
  }

  get hasTemplate(): boolean { return true; }

  parseHttpErrorResponse(error: HttpErrorResponse): string {
    console.log("parseHttpErrorResponse", error);  

    const e = error.error; const i = (e? e.toString().indexOf(":"): -1), j = (e?  e.toString().indexOf("at "): -1);
 

    return e && i !== -1 && j >0? e.substr(i+2, j-(i+3)): e;
  }
  //#endregion

  //#region Event hanlders.
  downloadTemplate() {
     this.http.post(this.fileUploadData.exportImportTemplateUrl +"/"+ this.fileUploadData.dataImportTypes[0], {}, { responseType: 'blob' }).subscribe(blob => {
        const a = document.createElement('a')
        const objectUrl = URL.createObjectURL(blob)
        a.href = objectUrl;
        a.download = "CMS Bulk Upload "+ this.importTypeTitle +" Template.xlsx";
        a.click();
        URL.revokeObjectURL(objectUrl);
    });
  }

  onFileNameKeyDown(event:KeyboardEvent) { console.log("event.key ", event.key);
    if (event.key !== 'Tab') {
      event.preventDefault(); event.stopPropagation(); this.fileUpload?.nativeElement.click();
    }
  }

  onFileSelected(event:any) { if (event.target.files[0]) this.processFile(event.target.files[0]); }

  onFileDnd(files:File[]) { if (files[0]) this.processFile(files[0]); }

  showImportDeatils(dto: FileUploadResultDto) {
    const dialogConfig = new MatDialogConfig();

    dialogConfig.disableClose = dialogConfig.autoFocus = true; dialogConfig.width = "700px";
    dialogConfig.data = new KeyValuePair<FileUploadDialogData, FileUploadResultDto>(this.fileUploadData, dto);

    this.dialog.open(FileUploadResultDialogComponent, dialogConfig);
  }

  openUploadHistoryDialog() {
    const dialogConfig = new MatDialogConfig();

    dialogConfig.disableClose = dialogConfig.autoFocus = true; dialogConfig.width = "1320px";
    dialogConfig.data = this.fileUploadData;

    this.dialog.open(FileUploadHistoryDialogComponent, dialogConfig);
  }

  upload() {
    const formData = new FormData(); this.fileUploaded = true;console.log("file", this.file);

    //if (this.fileUploadData.uploadTokenName)
    //  formData.append(this.fileUploadData.uploadTokenName, this.fileUploadData.uploadToken);

    formData.append("dataImportType", DataImportTypes[(this.isUpdate?.value? this.fileUploadData.dataImportTypes[1]: this.fileUploadData.dataImportTypes[0])]); 
    formData.append("files", this.file);    

    this.fileUploadService.upload(this.fileUploadData.importUrl, formData).subscribe(
      data => {
        if (data.fileId > 0) {
           const m = "File has been uploaded, a total of "+ data.recordsUploaded +" record(s), "+ data.recordsAccepted +" record(s) were accepted, "+ data.recordsFailed +" record(s) failed validation.";

           if (data.recordsFailed > 0) {
            const dialogData = new ConfirmDialogModel(this.importTypeTitle +" Upload Details", m + '<br /><br />Do you want to view import failure details?');
            const dialogRef = this.dialog.open(ConfirmDialogComponent, { data: dialogData });
             dialogRef.afterClosed().subscribe(confirm => {
              if (confirm) {
                this.showImportDeatils(data);
              }
              else
                this.close(true);
             });
          }
          else {
            this.showSnackbar(m); this.close(true);
          }
        }
        else {
          this.showSnackbar("Failed to upload file.");

          console.log("FileUploadDialogComponent FileID < 1", data.fileId);
        }
      },
      error => { console.log("FileUploadDialogComponent Failed upload", error); let m = this.parseHttpErrorResponse(error); if (!(/^[a-zA-Z]$/.test(m))) m = ""; this.fileUploaded = false; this.showSnackbar("Failed file upload."+ (m? " ["+ m  +"]": "")); }
    );
  }

  close(upserted: boolean) {
    this.dialogRef.close({file:this.file, upserted:upserted}); 
  }
}


