import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { DiaMappingComponent } from './dia-mapping-component/dia-mapping.component'
import { DiaMappingRoutingModule } from './dia-mapping-routing.module';
import { DiaMappingService } from './dia-mapping.service';
import { MaterialModule } from '../../material.module';


@NgModule({
  declarations: [DiaMappingComponent],
  bootstrap: [DiaMappingComponent],
  imports: [
    CommonModule,
    DiaMappingRoutingModule,
    MaterialModule
  ],
  providers: [
    DiaMappingService
  ]
})
export class DiaMappingModule { }
