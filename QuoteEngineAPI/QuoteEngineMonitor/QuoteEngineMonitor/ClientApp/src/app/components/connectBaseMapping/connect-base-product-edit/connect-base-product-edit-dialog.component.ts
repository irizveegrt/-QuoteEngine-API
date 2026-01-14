import { Component, OnInit, Inject } from '@angular/core';
import { MAT_LEGACY_DIALOG_DATA as MAT_DIALOG_DATA, MatLegacyDialogRef as MatDialogRef } from '@angular/material/legacy-dialog';
import { UntypedFormArray, UntypedFormBuilder, UntypedFormGroup, Validators } from '@angular/forms';
import { UtilityService } from 'src/app/shared/services/utility.service';
import { ConnectBaseProductEditModel } from '../models/connect-base-mapping-edit-model';
import { GraniteErrorStateMatcher } from 'src/app/shared/validators/granite-error-state-matcher';
import { IConnectBaseProducts, IConnectBaseVendors } from '../models/connect-base-mapping-list-model';
import { ConnectBaseMappingService } from '../connect-base-mapping.service';
import { MatLegacySnackBar as MatSnackBar } from '@angular/material/legacy-snack-bar';


  @Component({
    selector: 'connect-base-product-edit-dialog',
    templateUrl: './connect-base-product-edit-dialog.component.html',
    styleUrls: ['./connect-base-product-edit-dialog.component.css', '../../../app-granite.component.css']
  })
export class ConnectBaseProductEditDialogComponent implements OnInit {
  constructor(
    private readonly dialogRef: MatDialogRef<ConnectBaseProductEditDialogComponent>,
    private readonly formBuilder: UntypedFormBuilder,
    private connectBaseMappingService: ConnectBaseMappingService,
    private _snackBar: MatSnackBar,
    @Inject(MAT_DIALOG_DATA) public data: Record<string, unknown>
  ) {
    this.productDetails = data.dataRow as ConnectBaseProductEditModel;
    this.editProduct = data.editProduct as boolean;    
  }

  editConnectBaseProductFormGroup: UntypedFormGroup = new UntypedFormGroup({}); 
  matcher: GraniteErrorStateMatcher = new GraniteErrorStateMatcher();
  productDetails: ConnectBaseProductEditModel;
  connectBaseProducts: IConnectBaseProducts[] = [];
  isLoading = false; 
  editProduct: boolean = true; 

  ngOnInit() {
    this.isLoading = true;
    this.initializeFormGroup();
    this.getProducts();
    this.setFormControlValues(this.editConnectBaseProductFormGroup, this.productDetails);
    this.editConnectBaseProductFormGroup.get("graniteProductGroup")?.setValidators(Validators.required);
    this.editConnectBaseProductFormGroup.get("graniteAccessType")?.setValidators(Validators.required); 
    }     

    initializeFormGroup(): void {
      this.editConnectBaseProductFormGroup = this.formBuilder.group({
        ...UtilityService.CreateFormGroupFromClass(new ConnectBaseProductEditModel(), this.formBuilder).controls
      });

     var providerNameFormGroup = this.editConnectBaseProductFormGroup.get("providerName");
     var graniteProviderNameFormGroup = this.editConnectBaseProductFormGroup.get("graniteProvider");

    if (providerNameFormGroup) {
      providerNameFormGroup.disable();
    }

    if (graniteProviderNameFormGroup) {
      graniteProviderNameFormGroup.disable();
    }

    if (!this.editProduct && providerNameFormGroup) {
      providerNameFormGroup.enable();
    }

    this.setProductsEnabled(false);
  }

  setProductsEnabled = (enable: boolean) => {
    var productName = this.editConnectBaseProductFormGroup.get("productName");
    var graniteProductGroup = this.editConnectBaseProductFormGroup.get("graniteProductGroup");
    var graniteAccessType = this.editConnectBaseProductFormGroup.get("graniteAccessType");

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
          this.connectBaseProducts = data;
          this.isLoading = false;        
          this.setProductsEnabled(true);
        }
      );
    }


  close(): void {
    this.dialogRef.close();
  }  

  getErrorMessage = (key: string) => {
    var field = this.editConnectBaseProductFormGroup.get(key);

    if (field && field.hasError("required")) {
      return "You must select a value";
    }

    return '';
  }

  saveClick(): void {
const savedData: ConnectBaseProductEditModel = new ConnectBaseProductEditModel();
      UtilityService.UpdateModelFromFormGroup(savedData, this.editConnectBaseProductFormGroup, '', false, true);    
    if (
       savedData.graniteProductGroup === undefined
        || savedData.graniteProductGroup === null
        || savedData.graniteProductGroup === ""
        || savedData.graniteAccessType === undefined
        || savedData.graniteAccessType === null
        || savedData.graniteAccessType === ""
        || savedData.connectBaseProductName === undefined
        || savedData.connectBaseProductName === null
        || savedData.connectBaseProductName === ""  
    ) {
      this._snackBar.open("Please complete all required* fields", "Close", {
        duration: 3000
      });
    this.editConnectBaseProductFormGroup.markAllAsTouched();    
    } 
    else {
      this.dialogRef.close({ mappingDetailsFormData: savedData });
    }
  }

  setFormControlValues(formGroup: UntypedFormGroup, classInstance: ConnectBaseProductEditModel): void {
    for (const key in formGroup.controls) {
      if (!Object.prototype.hasOwnProperty.call(formGroup.controls, key)) {
        continue;
      }

      if (formGroup.controls[key] instanceof UntypedFormGroup) {
        return this.setFormControlValues(
          formGroup.controls[key] as UntypedFormGroup,
          classInstance[key as keyof ConnectBaseProductEditModel] as unknown as ConnectBaseProductEditModel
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
              classInstance[key as keyof ConnectBaseProductEditModel] as unknown as ConnectBaseProductEditModel
            );
          }
        }

        return;
      }

      if (!key.startsWith('_')) {
        const instance = classInstance[
          key as keyof ConnectBaseProductEditModel
        ] as unknown as ConnectBaseProductEditModel;

        const value = instance?.toString() ?? '';
        formGroup.controls[key].setValue(value, {
          onlySelf: true,
          emitEvent: false
        });
      }
    }
  }
  

}
