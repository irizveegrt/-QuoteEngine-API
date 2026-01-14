import { MatLegacyTableDataSource as MatTableDataSource } from '@angular/material/legacy-table';

export interface IQuoteRequest {
  quoteRequestID: string;
  userEmail: string;
  quoteRequestStatus: string;
  customerName: string;
  contactName: string;
  email: string;
  phone: string;
  externalQuoteId: string;
  quoteRequestSourceId: string;
  locations: IQuoteLocation[];
  createdBy: string;
  createdDate: string;
  updatedDate: string;
}

export interface IQuoteLocation {
  quoteLocationID: number;
  name: string;
  phone: string;
  address: string;
  city: string;
  state: string;
  zip: string;
  notes: string;
  status: string;
  response: string;
  products: IQuoteLocationProduct[]  | MatTableDataSource<IQuoteLocationProduct>;
  createdBy: string;
  createdDate: string;
  updatedDate: string;
}

export interface IQuoteLocationProduct {
  graniteQuoteLocationProductID: string;
  productFamily: string;
  productType: string;
  accessType: string;
  accessType2: string;
  minSpeed: string;
  ipType: string;
  ipBlock: string;
  term: string;
  status: string;
  response: string;
  routerInfo: IQuoteLocationProductRouter;
  router: string,
  createdBy: string;
  createdDate: string;
  updatedDate: string;
}

export interface IQuoteLocationProductRouter {
  routerPartNumber: string;
  routerModelNumber: string;
}
