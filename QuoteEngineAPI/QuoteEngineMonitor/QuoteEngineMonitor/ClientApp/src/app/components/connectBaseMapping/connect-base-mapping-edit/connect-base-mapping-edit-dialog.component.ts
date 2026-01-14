import { Component, OnInit, Inject } from '@angular/core';
import { MAT_LEGACY_DIALOG_DATA as MAT_DIALOG_DATA, MatLegacyDialogRef as MatDialogRef } from '@angular/material/legacy-dialog';
import { UntypedFormArray, UntypedFormBuilder, UntypedFormGroup, Validators } from '@angular/forms';
import { UtilityService } from 'src/app/shared/services/utility.service';
import { ConnectBaseMappingEditModel } from '../models/connect-base-mapping-edit-model';
import { GraniteErrorStateMatcher } from 'src/app/shared/validators/granite-error-state-matcher';
import { IConnectBaseProducts, IConnectBaseVendors } from '../models/connect-base-mapping-list-model';
import { ConnectBaseMappingService } from '../connect-base-mapping.service';
import { MatLegacySelectChange as MatSelectChange } from '@angular/material/legacy-select';
import { MatLegacySnackBar as MatSnackBar } from '@angular/material/legacy-snack-bar';
import { Observable } from 'rxjs';
import { map, startWith } from 'rxjs/operators';
import { isEmpty } from 'lodash';

  @Component({
    selector: 'connect-base-mapping-edit-dialog',
    templateUrl: './connect-base-mapping-edit-dialog.component.html',
    styleUrls: ['./connect-base-mapping-edit-dialog.component.css', '../../../app-granite.component.css']
  })
export class ConnectBaseMappingDetailsDialogComponent implements OnInit {  
  constructor(
    private readonly dialogRef: MatDialogRef<ConnectBaseMappingDetailsDialogComponent>,
    private readonly formBuilder: UntypedFormBuilder,
    private connectBaseMappingService: ConnectBaseMappingService,
    private _snackBar: MatSnackBar,
    @Inject(MAT_DIALOG_DATA) public data: Record<string, unknown>
  ) {
    this.mappingDetails = data.dataRow as ConnectBaseMappingEditModel;
    this.editMapping = data.editMapping as boolean;
    this.connectBaseVendorsList = data.providerNames as IConnectBaseVendors[];  
    this.readOnly = data.readOnly as boolean
  }

  editConnectBaseMappingFormGroup: UntypedFormGroup = new UntypedFormGroup({}); 
  matcher: GraniteErrorStateMatcher = new GraniteErrorStateMatcher();
  mappingDetails: ConnectBaseMappingEditModel;
  connectBaseProducts: IConnectBaseProducts[] = [];
  allowedGraniteProductGroups: string[] = [];
  allowedGraniteAccessTypes: string[] = [];
  isLoading = false;
  connectBaseVendorsList: IConnectBaseVendors[] = [] ; 
  editMapping: boolean = true;  
  filteredProviderNameOptions: Observable<string[]> | undefined; 
  readOnly: boolean = false;
  
    getBoolean = (value: boolean | string | number) => {
      switch (value) {
        case true:
        case "true":
        case 1:
        case "1":
        case "on":
        case "yes":
          return true;
        default:
          return false;
      }
  }

  ngOnInit() {
    this.isLoading = true;
    this.initializeFormGroup();
    this.getProducts();
this.setFormControlValues(this.editConnectBaseMappingFormGroup, this.mappingDetails);
    this.editConnectBaseMappingFormGroup.get("graniteProductGroup")?.setValidators(Validators.required);
    this.editConnectBaseMappingFormGroup.get("graniteAccessType")?.setValidators(Validators.required);    

    this.filteredProviderNameOptions =
      this.editConnectBaseMappingFormGroup.controls.providerName.valueChanges.pipe(
        startWith(''),
        map((value) => this.filterText(value))
      );  
    }

    setGraniteProviderName(){
      var selectedProviderName =
      this.editConnectBaseMappingFormGroup.get('providerName')?.value as string;      
      var selectedGraniteProviderName = this.connectBaseVendorsList.filter((option) =>
        option.providerName.toLowerCase() == selectedProviderName.toLowerCase() && (selectedProviderName && selectedProviderName.trim() != '')
      ).map(item => item.graniteProvider)[0];   
      this.editConnectBaseMappingFormGroup.controls.graniteProvider.setValue(selectedGraniteProviderName);      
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

    if (!this.editMapping && providerNameFormGroup) {
      providerNameFormGroup.enable();
    }   

    this.setProductsEnabled(false);
  }

  setProductsEnabled = (enable: boolean) => {
    var productName = this.editConnectBaseMappingFormGroup.get("productName");
    var graniteProductGroup = this.editConnectBaseMappingFormGroup.get("graniteProductGroup");
    var graniteAccessType = this.editConnectBaseMappingFormGroup.get("graniteAccessType");

    if (enable) {
      productName?.enable();
      graniteProductGroup?.enable();
      graniteAccessType?.enable();
    } 
    else {      
      productName?.disable();
      graniteProductGroup?.disable();
      graniteAccessType?.disable();
    }
  
  }

    getProducts = () => {
      this.connectBaseMappingService.getAllConnectBaseProductList().subscribe(
        data => {
          this.connectBaseProducts = data.filter(item => isEmpty(item.inactiveDate)) ;
          this.isLoading = false;
          this.groupsAndAccessTypeCalc();
          this.setProductsEnabled(true);
          if (this.readOnly) {
            this.editConnectBaseMappingFormGroup.disable();
          }
        }
      );
    }

  groupsAndAccessTypeCalc = (clear = false) => {
    var productName = this.editConnectBaseMappingFormGroup.get("productName");
    var graniteProductGroupName = this.editConnectBaseMappingFormGroup.get("graniteProductGroup");
    this.allowedGraniteProductGroups = [];
    this.allowedGraniteAccessTypes = [];
    this.connectBaseProducts.forEach(product => {
      if (product.connectBaseProductName.toUpperCase() === productName?.value.toUpperCase()) {
        if (!this.allowedGraniteProductGroups.includes(product.graniteProductGroup)) {
          this.allowedGraniteProductGroups.push(product.graniteProductGroup);
        }

        if (
          product.connectBaseProductName.toUpperCase() ===
            productName?.value.toUpperCase() &&
          product.graniteProductGroup.toUpperCase() ===
            graniteProductGroupName?.value.toUpperCase() &&
          !this.allowedGraniteAccessTypes.includes(product.graniteAccessType)
        ) {
          this.allowedGraniteAccessTypes.push(product.graniteAccessType);
        }

        if (clear) {
          var graniteProductGroup = this.editConnectBaseMappingFormGroup.get("graniteProductGroup");
          var graniteAccessType = this.editConnectBaseMappingFormGroup.get("graniteAccessType");

          graniteProductGroup?.setValue("");
          graniteAccessType?.setValue("");


          graniteProductGroup?.markAsDirty();
          graniteAccessType?.markAsDirty();
          graniteProductGroup?.markAsTouched();
          graniteAccessType?.markAsTouched();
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

  getErrorMessage = (key: string) => {
    var field = this.editConnectBaseMappingFormGroup.get(key);

    if (field && field.hasError("required")) {
      return key == 'providerName' ? "Vendor is not valid or Add one from the Vendors tab." : "You must select a value.";
    }

    return '';
  }

  saveClick(): void {
const savedData: ConnectBaseMappingEditModel = new ConnectBaseMappingEditModel();
      UtilityService.UpdateModelFromFormGroup(savedData, this.editConnectBaseMappingFormGroup, '', false, true);    
    if (
       savedData.graniteProductGroup === undefined
        || savedData.graniteProductGroup === null
        || savedData.graniteProductGroup === ""
        || savedData.graniteAccessType === undefined
        || savedData.graniteAccessType === null
        || savedData.graniteAccessType === ""
        || savedData.providerName === undefined
        || savedData.providerName === null
        || savedData.providerName === ""
        || savedData.graniteProvider === undefined
        || savedData.graniteProvider === null
        || savedData.graniteProvider === ""
    ) {    
      this.checkGraniteProviderName();
      this._snackBar.open("Please complete all required* fields", "Close", {
        duration: 3000
      });      

      this.editConnectBaseMappingFormGroup.markAllAsTouched();       
    } 
    else {
      this.dialogRef.close({ mappingDetailsFormData: savedData });
    }
  }

  checkGraniteProviderName(){
      var selectedGraniteProviderName =
      this.editConnectBaseMappingFormGroup.get('graniteProvider')?.value as string;
      if(isEmpty(selectedGraniteProviderName)){
        var providerName = this.editConnectBaseMappingFormGroup.get("providerName");
        var graniteProvider = this.editConnectBaseMappingFormGroup.get("graniteProvider");

          providerName?.setValue("");
          providerName?.markAsDirty();
          providerName?.markAsTouched();
                  
          graniteProvider?.markAsDirty();         
          graniteProvider?.markAsTouched();
      }
    }

  setFormControlValues(formGroup: UntypedFormGroup, classInstance: ConnectBaseMappingEditModel): void {
    for (const key in formGroup.controls) {
      if (!Object.prototype.hasOwnProperty.call(formGroup.controls, key)) {
        continue;
      }

      if (formGroup.controls[key] instanceof UntypedFormGroup) {
        return this.setFormControlValues(
          formGroup.controls[key] as UntypedFormGroup,
          classInstance[key as keyof ConnectBaseMappingEditModel] as unknown as ConnectBaseMappingEditModel
        );
      }

      if (formGroup.controls[key] instanceof UntypedFormArray) {
        const { controls } = formGroup.controls[key] as unknown as { controls: UntypedFormArray };

        for (const faKey in controls) {
          if (!Object.prototype.hasOwnProperty.call(controls, faKey)) {
            continue;
          }

          const faControl = controls.get(faKey);

          if (faControl instanceof UntypedFormGroup) {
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

  filterText(value: string): string[] {   
      const filterValue = value.toLowerCase();
      return this.connectBaseVendorsList.filter((option) =>
        option.providerName.toLowerCase().includes(filterValue)
      ).map(item => item.providerName);    
  }
}
