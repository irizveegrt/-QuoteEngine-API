import { Component, OnDestroy, OnInit, Inject, NgZone, ViewChild } from '@angular/core';
import { FormControl, FormGroup, UntypedFormBuilder, Validators } from '@angular/forms';
import { Router } from '@angular/router';

import { MAT_LEGACY_DIALOG_DATA as MAT_DIALOG_DATA, MatLegacyDialogRef as MatDialogRef } from "@angular/material/legacy-dialog";
import { MatLegacyAutocompleteTrigger as MatAutocompleteTrigger } from '@angular/material/legacy-autocomplete';
import { MatLegacySnackBar as MatSnackBar } from '@angular/material/legacy-snack-bar';
import { MatDatepickerInputEvent } from '@angular/material/datepicker';

import { Observable, Subject, ReplaySubject } from 'rxjs';
import { startWith, map, takeUntil } from 'rxjs/operators';

import { LookupItem } from '../../../shared/models/lookupItem';
import { ContractTypes } from '../../../shared/models/constants';

import { UtilityService } from '../../../shared/services/utility.service';

import { IQuoteRequest } from '../models/quote-model';
import { QuoteService } from '../quote.service';

@Component({
  selector: 'quote-details-dialog',
  templateUrl: './quote-details-dialog.component.html',
  styleUrls: ['./quote-details-dialog.component.css', '../../../app-granite.component.css']
})

export class QuoteDetaislDialogComponent implements OnInit, OnDestroy  { 
  constructor(private quoteService: QuoteService, private utilityService: UtilityService, private fb: UntypedFormBuilder, private router: Router, private ngZone: NgZone, private snackBar: MatSnackBar, private dialogRef: MatDialogRef<QuoteDetaislDialogComponent>, @Inject(MAT_DIALOG_DATA) public quote: IQuoteRequest) {
    this.dialogTitle = "Quote ("+ quote.quoteRequestID +") "+ quote.customerName +" - "+ quote.contactName +" as of "+ quote.createdDate;
  }

  //#region Fields
  dialogTitle = "";

  private destroyed$: ReplaySubject<boolean> = new ReplaySubject(1);
  //#endregion

  ngOnDestroy() { this.destroyed$.next(true); this.destroyed$.complete(); }
    
  ngOnInit(): void {  }

  //#region Helpers
  showSnackbar(msg: string) { this.snackBar.open(msg, 'Dismiss', { verticalPosition: 'top', duration:(1000*4) }); }

  close() {
    this.ngZone.run(() => { this.dialogRef.close() });
  }
  // #endregion
}


