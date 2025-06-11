import { UtilityService } from "src/app/shared/services/utility.service";

export class ConnectBaseMappingEditModel implements Record<string , unknown> {
  [index: string ]: unknown;

  @UtilityService.FormControlName()
  providerMappingID: string | null = null;

  @UtilityService.FormControlName()
  providerName: string | null = null;

  @UtilityService.FormControlName()
  productName: string | null = null;

  @UtilityService.FormControlName()
  productTech: string | null = null;

  @UtilityService.FormControlName()
  graniteProvider: string | null = null;

  @UtilityService.FormControlName()
  graniteProductGroup: string | null = null;

  @UtilityService.FormControlName()
  graniteAccessType: string | null = null;

  @UtilityService.FormControlName()
  notes: string | null = null;

  @UtilityService.FormControlName()
  ebondedCarrier: boolean | null = false;

  @UtilityService.FormControlName()
  inactiveDate: Date | null = null;

  editMapping: boolean | null = true;
}

export class ConnectBaseVendorEditModel implements Record<string, unknown> {
  [index: string]: unknown;

  @UtilityService.FormControlName()
  providerMappingID: string | null = null;

  @UtilityService.FormControlName()
  providerName: string | null = null;

  @UtilityService.FormControlName()
  graniteProvider: string | null = null;

  @UtilityService.FormControlName()
  inactiveDate: Date | null = null;

  @UtilityService.FormControlName()
  notes: string | null = null;

  editVendor: boolean | null = true;
}

export class ConnectBaseProductEditModel implements Record<string, unknown> {
  [index: string]: unknown;

  @UtilityService.FormControlName()
  productCombinationID: string | null = null;

  @UtilityService.FormControlName()
  connectBaseProductName: string | null = null;

  @UtilityService.FormControlName()
  graniteProductGroup: string | null = null;

  @UtilityService.FormControlName()
  graniteAccessType: string | null = null;

  @UtilityService.FormControlName()
  inactiveDate: Date | null = null;

  @UtilityService.FormControlName()
  notes: string | null = null;

  editProduct: boolean | null = true;
}