import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';

import { SharedModule } from '../shared/shared.module';

import { LandingRoutingModule } from './landing.routing';
import { BlockedComponent } from './blocked.component';
import { LandingService } from './landing.service';

@NgModule({
    imports: [
        CommonModule,
        LandingRoutingModule,
        FormsModule,
        ReactiveFormsModule,
        SharedModule
    ],
    declarations: [
        BlockedComponent,
    ],
    providers: [LandingService]
})
export class LandingModule { }
