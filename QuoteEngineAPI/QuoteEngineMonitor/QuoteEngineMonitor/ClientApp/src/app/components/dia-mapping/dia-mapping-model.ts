import { UtilityService } from "../../shared/services/utility.service";

export interface IDIAGraniteNetMapping {
  id: number;
  providerName: string;
  standardizedName: string;
  networkStatus: string;
  productType: string;
  isActive: boolean;
}

export class GraniteNetMappingModel implements Record<string, unknown> {
  [index: string]: unknown;

  @UtilityService.FormControlName()
  id: number | null = null;

  @UtilityService.FormControlName()
  providerName: string | null = null;

  @UtilityService.FormControlName()
  standardizedName: string | null = null;

  @UtilityService.FormControlName()
  productType: string | null = null;

  @UtilityService.FormControlName()
  networkStatus: string | null = null;

  @UtilityService.FormControlName()
  isActive: boolean | null = null;
}

export interface SaveDetails {
  errorMessage: string;
  isSuccessful: boolean;
}
