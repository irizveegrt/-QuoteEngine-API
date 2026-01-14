import { Component, ElementRef, OnInit, OnDestroy, ViewChild, NgZone, ChangeDetectorRef } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormControl } from '@angular/forms';
import { Router } from '@angular/router';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';

import { MatLegacyDialog as MatDialog, MatLegacyDialogConfig as MatDialogConfig } from "@angular/material/legacy-dialog";
import { MatLegacySnackBar as MatSnackBar } from '@angular/material/legacy-snack-bar';

import {Observable, ReplaySubject} from 'rxjs';
import { environment } from '.././../../../environments/environment';

import { ProgressBarService } from '../../../shared/components/progress-bar/progress-bar.service';
import { AuthorizationService } from '../../../shared/services/authorization.service';
import { PersistanceService } from '../../../shared/services/persistance.service';

@Component({
  selector: 'healthcheck-container',
  templateUrl: './healthcheck-container.component.html',
  styleUrls: [ '../../../app-granite.component.css', './healthcheck-container.component.css']
})
export class HealthcheckContainerComponent implements OnInit, OnDestroy {
  constructor(public sanitizer: DomSanitizer, public authorizationService: AuthorizationService, public persistanceService: PersistanceService, protected progressBarService: ProgressBarService, private dialog: MatDialog, private datePipe: DatePipe, private ngZone: NgZone, private router: Router, private snackBar: MatSnackBar,
    private readonly changeDetectorRef: ChangeDetectorRef
  ) {
      // NOP.
  }

  @ViewChild('iframe') iframe: ElementRef | null = null;

  public url = environment.apiUrl +'/healthchecks-ui';
  public urlSafe: SafeResourceUrl | null = null;

  private destroyed$: ReplaySubject<boolean> = new ReplaySubject(1);

  ngOnInit(): void { this.urlSafe = this.sanitizer.bypassSecurityTrustResourceUrl(this.url); }
  ngOnDestroy() { this.destroyed$.next(true); this.destroyed$.complete(); }

  ngAfterContentChecked(): void {
    this.changeDetectorRef.detectChanges();
  }

  // #region Utlity functions
   // #endregion

  // #region
  // #endregion
}
