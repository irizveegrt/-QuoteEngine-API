export interface IConnectBaseMappingList {
  providerMappingID: string;
  providerName: string;
  productName: string;
  productTech: string;
  graniteProvider: string;
  graniteProductGroup: string;
  graniteAccessType: string;
  notes: string;
  mappingInactiveDate: string;
  providerInactiveDate: string;  
  productInactiveDate: string;
  inactiveDate: string;
  ebondedCarrier: boolean;
  customProducts: string;
  updatedBy: string;
  updatedDate: string;
}

export interface IConnectBaseVendors {
  providerMappingID: string;
  providerName: string;
  graniteProvider: string;
  notes: string;
  createdBy: string;
  createdDate: string;
  updatedBy: string;
  updatedDate: string;
  inactiveDate: string;
}

export interface IConnectBaseProducts {
  productCombinationID: string;
  connectBaseProductName: string;
  graniteProductGroup: string;
  graniteAccessType: string;
  createdBy: string;
  createdDate: string;
  updatedBy: string;
  updatedDate: string;
  inactiveDate: string;
}

export interface ISaveDetails {
  isSuccessful : boolean;
  errorMessage : string;
}

export interface IConnectBaseMappingImport extends IConnectBaseMappingList {
  isSuccessful: boolean;
  result: string;
}