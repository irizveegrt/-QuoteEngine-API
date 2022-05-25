export enum AppPermissions        { BulkUpload="BB92E18F-A9F6-4675-93AC-6F5800996CCE", ContractProductScreen="B45842C4-6EF6-4C17-86D6-58489DDF9E8F", ContractScreen="A4DC506E-0198-4D8C-80AA-1C206B3417FB", ProductScreen="33DCE0F0-EAEC-4CA4-842A-22097C52B532", VendorScreen="5153A193-F284-4C7C-8574-53766B0D905C"}
export enum AppRoles              { CmsReader=406, CmsEditor=407, CmsSuperEditor=408, CmsAdmin=409 }
export enum SortAttachmentColumns { AttachmentName, DocumentType, FileType, FileSize, UserName, Date, FilePath }
export enum SortContractColumns   { ContractName, MasterContractName, VendorName, StartDate, EndDate, ContractType, CustomerName, Pnum, SpecialPricing, Description }
export enum ContractTypes         { Standard=1, "Customer Specific"=2, ICB=3 }
export enum DataImportTypes       { ContractAdd=1, CostItemAdd=2, CostItemUpdate=3, ProductAdd=4 }
export enum SortDirections        { Ascending, Descending }
export enum SortHistoryColumns    { User, UpdateTime, Entity, Attribute, Description, PreviousValue, CurrentValue }
export enum SortProductColumns    { Name, ProductLayer, ProductType, AccessType, ElementType }
export enum SortCostCatalogColumns{ ProductName, ProductLayer, ProductType, AccessType, ElementType, VendorName, ContractName, Cost, Currency, CostUnit, Frequency, ElementQuantity, AccessSubtype,  OrderType, 
                                   VolumeType, VolumeMin, VolumeMax, Term, GeoCountry, GeoState, GeoCity, Tier, OperatingCompanyNumber, DensityZone, DataPlan, Download, Upload, ClassOfService, IPType, Port, HandoffType }
export enum SortServiceColumns    { Name, CircuitType, AccessMethod, Inventory, Circuit, ExtraInfo, UserName, CreateDate, Customer }
export enum SortVendorColumns     { Vendor, MasterVendor, Contracts, Services, Products }
export enum PeriodUnits           { Day=1, Months = 2, Year = 3 }
export enum StartingPoints        { InvoiceDate = 1, InvoiceDueDate = 2, ServiceCompletionDate = 3 }
