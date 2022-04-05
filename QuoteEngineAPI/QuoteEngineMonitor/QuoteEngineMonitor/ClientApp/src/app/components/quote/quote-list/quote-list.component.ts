import { Component, ElementRef, OnInit, OnDestroy, ViewChild, NgZone } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormControl } from '@angular/forms';
import { Router } from '@angular/router';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';

import { MatDialog, MatDialogConfig } from "@angular/material/dialog";
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatAutocompleteTrigger } from '@angular/material/autocomplete';

import {Observable, ReplaySubject} from 'rxjs';
import {startWith, map, take, takeUntil} from 'rxjs/operators';

import { SortDirections, SortVendorColumns, AppPermissions } from '../../../shared/models/constants';
import { ConfirmDialogModel, ConfirmDialogComponent } from '../../../shared/components/confirm-dialog/confirm-dialog.component';
import { ProgressBarService } from '../../../shared/components/progress-bar/progress-bar.service';
import { AuthorizationService } from '../../../shared/services/authorization.service';
import { PersistanceService } from '../../../shared/services/persistance.service';
import { QuoteDto } from '../models/quoteDto';
import { QuoteService } from '../quote.service';


@Component({
  selector: 'quote-list',
  templateUrl: './quote-list.component.html',
  styleUrls: [ '../../../app-granite.component.css', './quote-list.component.css']
})
export class QuoteListComponent implements OnInit, OnDestroy {
  constructor(public sanitizer: DomSanitizer, public authorizationService: AuthorizationService, public persistanceService: PersistanceService, private quoteService: QuoteService, protected progressBarService: ProgressBarService, private dialog: MatDialog, private datePipe: DatePipe, private ngZone: NgZone, private router: Router, private snackBar: MatSnackBar) {
    // this.urlSafe = this.sanitizer.bypassSecurityTrustUrl(this.url); 
  }

  @ViewChild('iframe') iframe: ElementRef | null = null;

  public url = 'http://localhost:54456/healthchecks-ui';
  public urlSafe: SafeResourceUrl | null = null;

  quotes: QuoteDto[] = [];
  private destroyed$: ReplaySubject<boolean> = new ReplaySubject(1);

    ngOnInit(): void { this.urlSafe = this.sanitizer.bypassSecurityTrustResourceUrl(this.url); this.loadQuotes(); }
  ngOnDestroy() { this.destroyed$.next(true); this.destroyed$.complete(); }

  // #region Utlity functions
  loadQuotes() {
    this.quoteService.getQuotes().pipe(take(1)).pipe(takeUntil(this.destroyed$)).subscribe(
      data => { this.quotes = data; /* this.updateQuotes(); */ },
      error => { console.log("loadQuotes failed", error); }
    );
  }
   // #endregion

  // #region
  // #endregion
}
