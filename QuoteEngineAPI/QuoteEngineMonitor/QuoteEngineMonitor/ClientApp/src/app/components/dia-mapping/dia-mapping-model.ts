import { UtilityService } from "../../shared/services/utility.service";

export interface IDIAGraniteNetMapping {
  providerName: string;
  networkStatus: string;
  productType: string;
}

export class GraniteNetMappingModel implements Record<string, unknown> {
  [index: string]: unknown;

  @UtilityService.FormControlName()
  providerName: string | null = null;

  @UtilityService.FormControlName()
  networkStatus: string | null = null;
}
