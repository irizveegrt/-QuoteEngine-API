export class FileUploadResultDto  {
    constructor(
        public fileId: number = 0,
        public recordsUploaded: number = 0,
        public recordsAccepted: number = 0,
        public recordsFailed: number = 0,
    ){}
}
