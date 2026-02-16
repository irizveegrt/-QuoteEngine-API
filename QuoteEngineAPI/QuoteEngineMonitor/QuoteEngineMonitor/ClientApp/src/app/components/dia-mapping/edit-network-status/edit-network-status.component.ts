import { Component, Inject, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { GraniteNetMappingModel, IDIAGraniteNetMapping } from '../dia-mapping-model';
import { UntypedFormArray, UntypedFormBuilder, ReactiveFormsModule, UntypedFormGroup } from '@angular/forms';
import { UtilityService } from '../../../shared/services/utility.service';
import { MatCheckboxChange } from '@angular/material/checkbox';
import { MatSnackBar } from '@angular/material/snack-bar';

@Component({
  selector: 'app-edit-network-status',
  templateUrl: './edit-network-status.component.html',
  styleUrls: ['./edit-network-status.component.css', '../../../app-granite.component.css'],
  standalone: false
})
export class EditNetworkStatusComponent implements OnInit {
  constructor(
    private readonly dialogRef: MatDialogRef<EditNetworkStatusComponent>,
    private readonly formBuilder: UntypedFormBuilder,
    private _snackBar: MatSnackBar,
    @Inject(MAT_DIALOG_DATA) public data: Record<string, unknown>
  ) {
    this.networkDetails = data.dataRow as GraniteNetMappingModel;
    this.selectedProduct = this.networkDetails.productType as string;
  }

  ngOnInit() {
    this.initializeFormGroup();
    this.setFormControlValues(this.networkForm, this.networkDetails);
  }

  networkDetails: GraniteNetMappingModel;
  networkForm: UntypedFormGroup = new UntypedFormGroup({});
  productTypes = ["DIA", "GSE", "PIP"];
  selectedProduct = "";

  saveClick(): void {
    const saveData = new GraniteNetMappingModel();
    UtilityService.UpdateModelFromFormGroup(saveData, this.networkForm, '', false, true);

    if (
      saveData.providerName === undefined
      || saveData.providerName === null
      || saveData.providerName === ""
      || saveData.standardizedName === undefined
      || saveData.standardizedName === null
      || saveData.standardizedName === ""
      || saveData.productType === null
      || saveData.productType === ""
    ) {
      this._snackBar.open("Please complete all required* fields", "Close", {
        duration: 3000
      });  
    }
    else {
      this.dialogRef.close({ saveData: saveData });
    }    
  }

  closeClick(): void {
    this.dialogRef.close();
  }

  onCheckboxChange(event: MatCheckboxChange) {
    if (event.checked === true) {
      this.networkForm.controls.networkStatus.setValue('Yes');
    }
    else {
      this.networkForm.controls.networkStatus.setValue('No');
    }
  }

  onIsActiveCheckboxChange(event: MatCheckboxChange) {
    if (event.checked === true) {
      this.networkForm.controls.isActive.setValue(true);
    }
    else {
      this.networkForm.controls.isActive.setValue(false);
    }
  }

  getBoolean = () => {
    const formValues = this.networkForm.value;

    if (formValues.networkStatus) {
      if (formValues.networkStatus.toLowerCase() === 'yes') {
        return true;
      }
      else {
        return false;
      }
    }
    else {
      return false;
    }
  }

  getIsActiveBoolean = () => {
    const formValues = this.networkForm.value;

    if (formValues.isActive) {
      return formValues.isActive;
    }
    else {
      return false;
    }
  }

  initializeFormGroup(): void {
    this.networkForm = this.formBuilder.group({
      ...UtilityService.CreateFormGroupFromClass(new GraniteNetMappingModel(), this.formBuilder).controls
    });
  }

  setFormControlValues(formGroup: UntypedFormGroup, classInstance: GraniteNetMappingModel): void {
    for (const key in formGroup.controls) {
      if (!Object.prototype.hasOwnProperty.call(formGroup.controls, key)) {
        continue;
      }

      if (formGroup.controls[key] instanceof UntypedFormGroup) {
        return this.setFormControlValues(
          formGroup.controls[key] as UntypedFormGroup,
          classInstance[key as keyof GraniteNetMappingModel] as unknown as GraniteNetMappingModel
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
              classInstance[key as keyof GraniteNetMappingModel] as unknown as GraniteNetMappingModel
            );
          }
        }

        return;
      }

      if (!key.startsWith('_')) {
        const instance = classInstance[
          key as keyof IDIAGraniteNetMapping
        ] as unknown as IDIAGraniteNetMapping;

        const value = instance?.toString() ?? '';
        formGroup.controls[key].setValue(value, {
          onlySelf: true,
          emitEvent: false
        });
      }
    }
  }
}
