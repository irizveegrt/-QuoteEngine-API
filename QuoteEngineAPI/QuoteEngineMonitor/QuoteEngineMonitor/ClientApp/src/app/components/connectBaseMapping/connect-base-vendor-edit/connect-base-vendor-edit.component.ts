import { Component, Inject, OnInit } from '@angular/core';
import { MAT_LEGACY_DIALOG_DATA as MAT_DIALOG_DATA, MatLegacyDialogRef as MatDialogRef } from '@angular/material/legacy-dialog';
import { ConnectBaseVendorEditModel } from '../models/connect-base-mapping-edit-model';
import { UtilityService } from 'src/app/shared/services/utility.service';
import { UntypedFormArray, UntypedFormBuilder, UntypedFormGroup } from '@angular/forms';
import { MatLegacySnackBar as MatSnackBar } from '@angular/material/legacy-snack-bar';

@Component({
  selector: 'app-connect-base-vendor-edit',
  templateUrl: './connect-base-vendor-edit.component.html',
  styleUrls: ['./connect-base-vendor-edit.component.css', '../../../app-granite.component.css']
})
export class ConnectBaseVendorEditComponent implements OnInit {

  vendorDetails: ConnectBaseVendorEditModel;
  editVendorFormGroup: UntypedFormGroup = new UntypedFormGroup({});
  editVendor: boolean = true;

  constructor(
    private readonly dialogRef: MatDialogRef<ConnectBaseVendorEditComponent>,
    private readonly formBuilder: UntypedFormBuilder,
    private _snackBar: MatSnackBar,
    @Inject(MAT_DIALOG_DATA) public data: Record<string, unknown>
  ) {
    this.vendorDetails = data.dataRow as ConnectBaseVendorEditModel;
    this.editVendor = data.editVendor as boolean;
  }

  ngOnInit(): void {
    this.initializeFormGroup();
    this.setFormControlValues(this.editVendorFormGroup, this.vendorDetails);    
  }

  initializeFormGroup(): void {
    this.editVendorFormGroup = this.formBuilder.group({
      ...UtilityService.CreateFormGroupFromClass(new ConnectBaseVendorEditModel(), this.formBuilder).controls
    });
  }

  setFormControlValues(formGroup: UntypedFormGroup, classInstance: ConnectBaseVendorEditModel): void {
    for (const key in formGroup.controls) {
      if (!Object.prototype.hasOwnProperty.call(formGroup.controls, key)) {
        continue;
      }

      if (formGroup.controls[key] instanceof UntypedFormGroup) {
        return this.setFormControlValues(
          formGroup.controls[key] as UntypedFormGroup,
          classInstance[key as keyof ConnectBaseVendorEditModel] as unknown as ConnectBaseVendorEditModel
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
              classInstance[key as keyof ConnectBaseVendorEditModel] as unknown as ConnectBaseVendorEditModel
            );
          }
        }

        return;
      }

      if (!key.startsWith('_')) {
        const instance = classInstance[
          key as keyof ConnectBaseVendorEditModel
        ] as unknown as ConnectBaseVendorEditModel;

        const value = instance?.toString() ?? '';
        formGroup.controls[key].setValue(value, {
          onlySelf: true,
          emitEvent: false
        });
      }
    }
  }

  saveClick(): void {
    const saveData: ConnectBaseVendorEditModel = new ConnectBaseVendorEditModel();
    UtilityService.UpdateModelFromFormGroup(saveData, this.editVendorFormGroup, '', false, true);

    if (
      saveData.providerName === undefined
      || saveData.providerName === null
      || saveData.providerName === ""
      || saveData.graniteProvider === undefined
      || saveData.graniteProvider === null
      || saveData.graniteProvider === ""
    ) {
      this._snackBar.open("Please complete all required* fields", "Close", {
        duration: 3000
      });
      this.editVendorFormGroup.markAllAsTouched(); 
    }
    else {
      this.dialogRef.close({ vendorDetailsFormData: saveData });
    }
  }

  close(): void {
    this.dialogRef.close();
  }

    getErrorMessage = (key: string) => {
    var field = this.editVendorFormGroup.get(key); 

    if (field && field.hasError("required")) {
      return "You must select a value";
    }

    return '';
  }

}
