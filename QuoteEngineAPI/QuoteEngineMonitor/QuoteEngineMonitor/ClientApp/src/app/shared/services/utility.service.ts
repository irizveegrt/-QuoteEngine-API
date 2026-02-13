
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { of, forkJoin, Observable, Subject } from 'rxjs';
import { catchError, shareReplay, publishReplay, refCount, map } from 'rxjs/operators';

import { User } from '../models/user';
import { ComponentBaseService } from './component-base.service';
import { AbstractControl, UntypedFormBuilder, UntypedFormControl, UntypedFormGroup, Validators } from '@angular/forms';
import 'reflect-metadata';
import { LookupItem } from '../models/lookupItem';
import * as moment from 'moment';

@Injectable()
export class UtilityService {

  static readonly FORM_CONTROL_DISABLED: string = 'FormControlDisabled';
  static readonly FORM_CONTROL_NAME: string = 'FormControlName';
  static readonly FORM_CONTROL_VALIDATOR_MAX_LENGTH: string = 'FormControlValidatorMaxLength';
  static readonly FORM_CONTROL_VALIDATOR_MIN_LENGTH: string = 'FormControlValidatorMinLength';
  static readonly FORM_CONTROL_VALIDATOR_PATTERN: string = 'FormControlValidatorPattern';
  static readonly FORM_CONTROL_VALIDATOR_REQUIRED: string = 'FormControlValidatorRequired';
  static readonly REQUIRED_DISPLAY: string = 'RequiredToBeDisplayed';

  public leftPad(val:number, resultLength = 2, leftpadChar = '0'): string {  return (String(leftpadChar).repeat(resultLength) + String(val)).slice(String(val).length); }

  public normalizeValue(value: string): string { return value? value.toLowerCase().replace(/\s/g, ''): ""; }

  public splitCamelCase(s: string) { return s.replace(/([a-z])([A-Z])/g, '$1 $2'); }

  public isValidDate(date: string) { return date && date !== "1900-01-01T00:00:00" && date !== "0001-01-01T00:00:00"; }

  public dateAsYYYYMMDDTHHNNSS(dateStr:string): string {
    const date = new Date(dateStr);
    return date.getFullYear()
            + '-' + this.leftPad(date.getMonth() + 1, 2)
            + '-' + this.leftPad(date.getDate(), 2)
            + 'T' + this.leftPad(date.getHours(), 2)
            + ':' + this.leftPad(date.getMinutes(), 2)
            + ':' + this.leftPad(date.getSeconds(), 2);
  }

  keyPressAlphaNumeric(event: any) {

    const key = String.fromCharCode(event.keyCode);

    if (/[a-zA-Z0-9]/.test(key)) {
      return true;
    }
    else {
      event.preventDefault(); return false;
    }
  }

  stringify(o: object) { return JSON.stringify(o); }

  public static HasMetaDataValue(object: Object, field: string, metaData: string): boolean {
    return Reflect.hasMetadata(metaData, object, field);
  }

  public static GetMetaDataValue(object: Object, field: string, metaData: string): string {
    return Reflect.getMetadata(metaData, object, field);
  }

  public static FormControlDisabled(isDisabled = false): {
    (target: CallableFunction): void;
    (target: any, propertyKey: string | symbol): void;
  } {
    return Reflect.metadata(this.FORM_CONTROL_DISABLED, isDisabled);
  }

  public static FormControlName(): {
    (target: CallableFunction): void;
    (target: any, propertyKey: string | symbol): void;
  } {
    return Reflect.metadata(this.FORM_CONTROL_NAME, '');
  }

  public static FormControlValidatorMaxLength(length: number | null = null): {
    (target: CallableFunction): void;
    (target: any, propertyKey: string | symbol): void;
  } {
    return Reflect.metadata(this.FORM_CONTROL_VALIDATOR_MAX_LENGTH, length);
  }

  public static FormControlValidatorMinLength(length: number| null = null): {
    (target: CallableFunction): void;
    (target: any, propertyKey: string | symbol): void;
  } {
    return Reflect.metadata(this.FORM_CONTROL_VALIDATOR_MIN_LENGTH, length);
  }

  public static FormControlValidatorPattern(pattern: string): {
    (target: CallableFunction): void;
    (target: any, propertyKey: string | symbol): void;
  } {
    return Reflect.metadata(this.FORM_CONTROL_VALIDATOR_PATTERN, pattern);
  }

  public static FormControlValidatorRequired(): {
    (target: CallableFunction): void;
    (target: any, propertyKey: string | symbol): void;
  } {
    return Reflect.metadata(this.FORM_CONTROL_VALIDATOR_REQUIRED, '');
  }


  public static CreateFormGroupFromClass(
    templateClass: Record<string, unknown>,
    formBuilder: UntypedFormBuilder
  ): UntypedFormGroup {
    const controls: Record<string, UntypedFormControl> = {};

    for (const key in templateClass) {
      if (!key.startsWith('_')) {
        const hasValue: boolean = UtilityService.HasMetaDataValue(
          templateClass,
          key,
          UtilityService.FORM_CONTROL_NAME
        );

        const isFormControlDisabled: boolean = UtilityService.HasMetaDataValue(
          templateClass,
          key,
          UtilityService.FORM_CONTROL_DISABLED
        );

        const hasValidatorPattern: boolean = UtilityService.HasMetaDataValue(
          templateClass,
          key,
          UtilityService.FORM_CONTROL_VALIDATOR_PATTERN
        );

        const validatorPattern: string = UtilityService.GetMetaDataValue(
          templateClass,
          key,
          UtilityService.FORM_CONTROL_VALIDATOR_PATTERN
        );

        const hasRequiredValidator: boolean = UtilityService.HasMetaDataValue(
          templateClass,
          key,
          UtilityService.FORM_CONTROL_VALIDATOR_REQUIRED
        );

        const hasValidatorMinLength: boolean = UtilityService.HasMetaDataValue(
          templateClass,
          key,
          UtilityService.FORM_CONTROL_VALIDATOR_MIN_LENGTH
        );

        const hasValidatorMaxLength: boolean = UtilityService.HasMetaDataValue(
          templateClass,
          key,
          UtilityService.FORM_CONTROL_VALIDATOR_MAX_LENGTH
        );

        if (hasValue) {
          controls[key] = new UntypedFormControl();
          controls[key].setValue('');

          if (isFormControlDisabled) {
            controls[key].disable({ onlySelf: true, emitEvent: false });
          }

          if (hasValidatorPattern && validatorPattern && validatorPattern !== '') {
            controls[key].setValidators([Validators.pattern(validatorPattern)]);
          }

          if (hasRequiredValidator) {
            controls[key].addValidators([Validators.required]);
          }

          if (hasValidatorMinLength) {
            const validatorMinLength: number = parseInt(
              UtilityService.GetMetaDataValue(
                templateClass,
                key,
                UtilityService.FORM_CONTROL_VALIDATOR_MIN_LENGTH
              ),
              10
            );

            controls[key].addValidators([Validators.minLength(validatorMinLength)]);
          }

          if (hasValidatorMaxLength) {
            const validatorMaxLength: number = parseInt(
              UtilityService.GetMetaDataValue(
                templateClass,
                key,
                UtilityService.FORM_CONTROL_VALIDATOR_MAX_LENGTH
              ),
              10
            );

            controls[key].addValidators([Validators.maxLength(validatorMaxLength)]);
          }
        }
      }
    }

    return formBuilder.group(controls);
  }

  public static UpdateModelFromFormGroup<T>(
    model: T,
    formGroup: UntypedFormGroup,
    modelSuffix: string,
    doNestedUpdate: boolean,
    lookupObj = false
  ): void {
    for (const key in formGroup.controls) {
      if (!key.startsWith('_')) {
        if (formGroup.controls[key] instanceof UntypedFormGroup && doNestedUpdate) {
          UtilityService.UpdateModelFromFormGroup(
            model[key as keyof T],
            formGroup.controls[key] as UntypedFormGroup,
            modelSuffix,
            doNestedUpdate
          );
        } else if (Object.prototype.hasOwnProperty.call(formGroup.controls, key)) {
          let modelKey: string = key.replace('Control', '');

          if (modelSuffix.length > 0) {
            modelKey = modelSuffix + modelKey.replace(/^\w/, (c: string): string => c.toUpperCase());
          }

          if (Object.prototype.hasOwnProperty.call(model, modelKey)) {
            const { value } = formGroup.controls[key] as { value: AbstractControl | string | boolean };

            if (modelKey.endsWith('Date')) {
              (model as unknown as Record<string, string | null>)[modelKey] =
                typeof value === 'undefined' || value === null || value === ''
                  ? null
                  : (value as string).length <= 10
                  ? moment.utc(value as string, 'MM/DD/YYYY').format('MM/DD/YYYY')
                  : moment.utc(value as string).format('MM/DD/YYYY');
            } else if (typeof model[key as keyof T] === 'boolean' || typeof value === 'boolean') {
              (model as unknown as Record<string, boolean>)[modelKey] = !(
                value === null ||
                value === '' ||
                value === false
              );
            } else if (model[key as keyof T] instanceof LookupItem && lookupObj) {
              if (value instanceof Object) {                
                (model as unknown as Record<string, string | AbstractControl>)[modelKey] = value || '';
              } else {                
                (model as unknown as Record<string, LookupItem>)[modelKey].name =
                  (value as string) || '';
              }
            } else {
              (model as unknown as Record<string, string | AbstractControl | boolean>)[modelKey] =
                value || '';
            }
          }
        }
      }
    }
  }  
}
