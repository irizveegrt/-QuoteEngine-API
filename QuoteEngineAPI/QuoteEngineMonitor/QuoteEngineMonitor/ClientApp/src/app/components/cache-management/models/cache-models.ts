export interface IStandardizedAddress {
  Address1: string;
  Address2: string;
  State: string;
  ZipCode: string;
  Country: string;
  CountryName: string;
  HouseNumber: string;
  StreetName: string;
  StreetSuffix: string;
  PreDirection: string;
  PostDirection: string;
  SuiteName: string;
  SuiteNumber: string;
  AddressExtras: string;
}

export interface IDBCacheRecord extends IStandardizedAddress {
  API: string;
  CreatedDate: Date;
  IsChecked: boolean;
}

interface GraniteChecked {
  IsChecked: boolean;
}

export interface IDialogClearCache extends GraniteChecked {
  Carrier: string;
}
