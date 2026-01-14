import { NgModule, APP_INITIALIZER } from '@angular/core';
import { BrowserModule } from "@angular/platform-browser";
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { CurrencyPipe, DatePipe } from '@angular/common'

//import { NgbModule } from '@ng-bootstrap/ng-bootstrap';
import { MatLegacyAutocompleteModule as MatAutocompleteModule } from '@angular/material/legacy-autocomplete';
import { MaterialModule } from '../material.module';

import { AppRoutingGuard } from './services/app-routing-guard.service';
import { AuthorizationService } from './services/authorization.service';
import { FileUploadService } from './services/file-upload.service';
import { RouteEventsService } from './services/route-events.service';
import { UserService } from './services/user.service';
import { UtilityService } from './services/utility.service';

import { ProgressBarService } from '../shared/components/progress-bar/progress-bar.service';
import { PersistanceService } from '../shared/services/persistance.service';

import { LooseCurrencyPipe } from './pipes/looseCurrency.pipe';
import { NullDatePipe } from './pipes/nullDate.pipe';
import { SafeUrlPipe } from './pipes/safeUrl.pipe';
import { SplitCamelCase } from './pipes/splitCamelCase.pipe';
import { YesNoPipe } from './pipes/yesNo.pipe';
import { ZeroToNaPipe } from './pipes/zeroToNa.pipe';


import { ConfirmDialogComponent } from './components/confirm-dialog/confirm-dialog.component';
import { FileUploadDialogComponent } from './components/file-upload-dialog/file-upload-dialog.component';
import { FileUploadResultDialogComponent } from './components/file-upload-dialog/file-upload-result-dialog/file-upload-result-dialog.component';
import { FileUploadHistoryDialogComponent } from './components/file-upload-dialog/file-upload-history-dialog/file-upload-history-dialog.component';
import { ProgressBarComponent } from './components/progress-bar/progress-bar.component';
import { TopNavComponent } from './components/top-nav/top-nav.component';

import { EditableComponent } from './components/editable/editable.component';

import { FileDndDirective } from './directives/file-dnd.directive';
import { CancelableOnEscapeDirective } from './directives/cancelable-on-escape.directive';
import { EditModeDirective } from './directives/edit-mode.directive';
import { EditableOnblueDirective } from './directives/editable-onblur.directive';
import { FavoriteLinkDirective } from './directives/favorite-link.directive';
import { UpdateableOnEnterDirective } from './directives/updateable-on-enter.directive';
import { ViewModeDirective } from './directives/view-mode.directive';
import { UniqueProductName } from './pipes/uniqueProductName';
import { UniqueGraniteProductGroup } from './pipes/uniqueGraniteProductGroup';
import { UniqueGraniteAccessType } from './pipes/uniqueGraniteAccessType';

@NgModule({
    imports: [
        BrowserModule,
        CommonModule,
        FormsModule,
        ReactiveFormsModule,
        MaterialModule,
        MatAutocompleteModule
    ],
    declarations: [
        ConfirmDialogComponent,
        EditableComponent,
        FileUploadDialogComponent,
        FileUploadResultDialogComponent,
        FileUploadHistoryDialogComponent,
        ProgressBarComponent,
        TopNavComponent,
        LooseCurrencyPipe,
        NullDatePipe,
        SafeUrlPipe,
        SplitCamelCase,
        UniqueProductName,
        UniqueGraniteProductGroup,
        UniqueGraniteAccessType,
        YesNoPipe,
        ZeroToNaPipe,
        CancelableOnEscapeDirective,
        FileDndDirective,
        EditableOnblueDirective,
        FavoriteLinkDirective,
        EditModeDirective,
        UpdateableOnEnterDirective,
        ViewModeDirective
    ],
    exports: [
        CancelableOnEscapeDirective,
        ConfirmDialogComponent,
        FileDndDirective,
        FileUploadDialogComponent,
        EditableComponent,
        EditableOnblueDirective,
        FavoriteLinkDirective,
        EditModeDirective,
        UpdateableOnEnterDirective,
        ViewModeDirective,
        ProgressBarComponent,
        TopNavComponent,
        LooseCurrencyPipe,
        NullDatePipe,
        SplitCamelCase,
        UniqueProductName,
        UniqueGraniteProductGroup,
        UniqueGraniteAccessType,
        SafeUrlPipe,
        YesNoPipe,
        ZeroToNaPipe
    ],
    providers: [
        {
            provide: APP_INITIALIZER,
            useFactory: initializeApp,
            multi: true,
            deps: [AuthorizationService]
        },
        AppRoutingGuard,
        RouteEventsService,
        AuthorizationService,
        FileUploadService,
        UserService,
        UtilityService,
        CurrencyPipe,
        DatePipe,
        PersistanceService,
        ProgressBarService
    ]
})
export class SharedModule { }

export function initializeApp(_authorizationService: AuthorizationService) {

  return () => { return _authorizationService.loadUser(); }
}
