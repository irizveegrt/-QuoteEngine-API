import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { DiaMappingComponent } from './dia-mapping-component/dia-mapping.component'
import { DiaMappingRoutingModule } from './dia-mapping-routing.module';


@NgModule({
  declarations: [DiaMappingComponent],
  bootstrap: [DiaMappingComponent],
  imports: [
    CommonModule,
    DiaMappingRoutingModule
  ]
})
export class DiaMappingModule { }
