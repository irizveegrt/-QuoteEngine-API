export class FileUploadHistoryDto  {
    constructor(
        public fileId: number = 0,
        public fileType: string = "",
        public fileName: string = "",
        public recordsUploaded: number = 0,
        public recordsAccepted: number = 0,
        public recordsFailed: number = 0,
        public userName: string = "",
        public startTime: string = "",
        public endTime: string = "",
    ){}
}
