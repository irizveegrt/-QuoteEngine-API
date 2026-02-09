import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { DiaMappingComponent } from './dia-mapping-component/dia-mapping.component'
import { DiaMappingRoutingModule } from './dia-mapping-routing.module';
import { DiaMappingService } from './dia-mapping.service';
import { MaterialModule } from '../../material.module';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { EditNetworkStatusComponent } from './edit-network-status/edit-network-status.component';

@NgModule({
  declarations: [DiaMappingComponent, EditNetworkStatusComponent],
  bootstrap: [DiaMappingComponent],
  imports: [
    CommonModule,
    DiaMappingRoutingModule,
    MaterialModule,
    FormsModule,
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule
  ],
  providers: [
    DiaMappingService
  ]
})
export class DiaMappingModule { }
