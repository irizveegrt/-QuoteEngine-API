import { Component, OnInit, Inject } from '@angular/core'; 
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { FormArray, FormBuilder, FormGroup } from '@angular/forms';
import { UtilityService } from 'src/app/shared/services/utility.service';
import { ConnectBaseMappingEditModel } from '../models/connect-base-mapping-edit-model';
import { GraniteErrorStateMatcher } from 'src/app/shared/validators/granite-error-state-matcher';
import { IConnectBaseProducts } from '../models/connect-base-mapping-list-model';
import { ConnectBaseMappingService } from '../connect-base-mapping.service';
import { FormControl } from '@angular/forms';
import { MatSelectChange } from '@angular/material/select';
  
  @Component({
    selector: 'connect-base-mapping-edit-dialog',
    templateUrl: './connect-base-mapping-edit-dialog.component.html',
    styleUrls: ['./connect-base-mapping-edit-dialog.component.css','../../../app-granite.component.css']
  })
  export class ConnectBaseMappingDetailsDialogComponent implements OnInit {
    constructor(     
      private readonly dialogRef: MatDialogRef<ConnectBaseMappingDetailsDialogComponent>,
      private readonly formBuilder: FormBuilder,
      private connectBaseMappingService: ConnectBaseMappingService,
      @Inject(MAT_DIALOG_DATA) public data: Record<string, unknown>
    ) {
      this.mappingDetails = data as ConnectBaseMappingEditModel;
         
    }  
    
    editConnectBaseMappingFormGroup: FormGroup = new FormGroup({});
    matcher: GraniteErrorStateMatcher = new GraniteErrorStateMatcher();
    mappingDetails: ConnectBaseMappingEditModel;
    connectBaseProducts: IConnectBaseProducts[] = [];
    allowedGraniteProductGroups: string[] = [];
    allowedGraniteAccessTypes: string[] = [];
    productNameControl = new FormControl();
    graniteProductGroupControl = new FormControl();
    graniteAccessTypeControl = new FormControl();
    myTest = "test";

    ngOnInit() {
      this.initializeFormGroup();
      this.getProducts();
      this.setFormControlValues(this.editConnectBaseMappingFormGroup, this.mappingDetails);

      if (this.mappingDetails.productName !== null && this.mappingDetails.productName !== "") {
        this.productNameControl.setValue(this.mappingDetails.productName);
      }

      if (this.mappingDetails.graniteProductGroup !== null && this.mappingDetails.graniteProductGroup !== "") {
        this.graniteProductGroupControl.setValue(this.mappingDetails.graniteProductGroup);
      }

      if (this.mappingDetails.graniteAccessType !== null && this.mappingDetails.graniteAccessType !== "") {
        this.graniteAccessTypeControl.setValue(this.mappingDetails.graniteAccessType);
      }      
    }

    initializeFormGroup(): void {
      this.editConnectBaseMappingFormGroup = this.formBuilder.group({
        ...UtilityService.CreateFormGroupFromClass(new ConnectBaseMappingEditModel(), this.formBuilder).controls
      });

      var providerNameFormGroup = this.editConnectBaseMappingFormGroup.get("providerName");
      var graniteProviderNameFormGroup = this.editConnectBaseMappingFormGroup.get("graniteProvider");

      if (providerNameFormGroup) {
        providerNameFormGroup.disable();
      }

      if (graniteProviderNameFormGroup) {
        graniteProviderNameFormGroup.disable();
      }
    }

    getProducts = () => {
      this.connectBaseMappingService.getAllConnectBaseProductList().subscribe(
        data => {
          this.connectBaseProducts = data;
          this.groupsAndAccessTypeCalc();
        }
      );
    }

    groupsAndAccessTypeCalc = () => {
      this.allowedGraniteProductGroups = [];
      this.allowedGraniteAccessTypes = [];
      this.connectBaseProducts.forEach(product => {
        if (product.connectBaseProductName.toUpperCase() === this.productNameControl.value.toUpperCase()) {
          if (!this.allowedGraniteProductGroups.includes(product.graniteProductGroup)) {
            this.allowedGraniteProductGroups.push(product.graniteProductGroup);
          }

          if (!this.allowedGraniteAccessTypes.includes(product.graniteAccessType)) {
            this.allowedGraniteAccessTypes.push(product.graniteAccessType);
          }
        }
      });
    }

    productNameChange = (event: MatSelectChange) => {
      this.groupsAndAccessTypeCalc();
    }

    close(): void {
      this.dialogRef.close();
    }

    saveClick(): void {
      const savedData: ConnectBaseMappingEditModel = new ConnectBaseMappingEditModel();
      UtilityService.UpdateModelFromFormGroup(savedData,this.editConnectBaseMappingFormGroup,'', false, true);        
      this.dialogRef.close({ mappingDetailsFormData: savedData });
    }  

    setFormControlValues(formGroup: FormGroup, classInstance: ConnectBaseMappingEditModel): void {
      for (const key in formGroup.controls) {
        if (!Object.prototype.hasOwnProperty.call(formGroup.controls, key)) {
          continue;
        }
  
        if (formGroup.controls[key] instanceof FormGroup) {
          return this.setFormControlValues(
            formGroup.controls[key] as FormGroup,
            classInstance[key as keyof ConnectBaseMappingEditModel] as unknown as ConnectBaseMappingEditModel
          );
        }
  
        if (formGroup.controls[key] instanceof FormArray) {
          const { controls } = formGroup.controls[key] as unknown as { controls: FormArray };
  
          for (const faKey in controls) {
            if (!Object.prototype.hasOwnProperty.call(controls, faKey)) {
              continue;
            }
  
            const faControl = controls.get(faKey);
  
            if (faControl instanceof FormGroup) {
              this.setFormControlValues(
                faControl,
                classInstance[key as keyof ConnectBaseMappingEditModel] as unknown as ConnectBaseMappingEditModel
              );
            }
          }
  
          return;
        }
  
        if (!key.startsWith('_')) {
          const instance = classInstance[
            key as keyof ConnectBaseMappingEditModel
          ] as unknown as ConnectBaseMappingEditModel;
  
          const value = instance?.toString() ?? '';
          formGroup.controls[key].setValue(value, {
                onlySelf: true,
                emitEvent: false
              });
        }
      }
    }
  }
