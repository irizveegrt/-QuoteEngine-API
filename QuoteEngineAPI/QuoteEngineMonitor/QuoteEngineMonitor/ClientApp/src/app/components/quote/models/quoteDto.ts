export class QuoteDto {
    constructor(
        public vendorId: number = 0,
        public vendorName: string = "",
        public masterVendorId: number = 0,
        public masterVendorName: string = "",
        public startDate: Date,
        public endDate: Date,
        public contractCount = 0,
        public productCount = 0,
        public serviceCount = 0,
        public products: [],
        public contracts: [],
        public services: [],
        public validation: string[]
    ){}
}
