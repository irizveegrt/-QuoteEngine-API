export interface QuoteRequestUI {
  quoteRequestID: string;
  quoteRequestStatus: string;
  customerName: string;
  contactName: string;
  email: string;
  phone: string;
  externalQuoteId: string;
  quoteRequestSourceId: string;
  locations: LocationUI[];
  createdBy: string;
  createdDate: string;
  updatedDate: string;
}

export interface LocationUI {
  quoteRequestDetailStatus: string;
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
  products: ProductUI[];
  createdBy: string;
  createdDate: string;
  updatedDate: string;
}

export interface ProductUI {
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
  routerInfo: RouterUI;
  createdBy: string;
  createdDate: string;
  updatedDate: string;
}

export interface RouterUI {
  routerPartNumber: string;
  routerModelNumber: string;
}
