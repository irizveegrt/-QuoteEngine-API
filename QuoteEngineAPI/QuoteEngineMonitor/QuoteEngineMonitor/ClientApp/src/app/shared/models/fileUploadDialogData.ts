import { DataImportTypes } from "./constants";
import { FileDto } from "./fileDto";
export class FileUploadDialogData {
    constructor(
        public dataImportTypes: DataImportTypes [], 
        public acceptedFileTypes: string = "",
        public acceptedFilesText: string = "",
        public exportImportTemplateUrl: string = "",
        public importUrl: string = "",
        public importFailureseUrl: string = "",
        public exportImportFailuresUrl: string = "",
        public importHistoryUrl: string = "",
        public exportImportFileUrl: string = "",
        public isValidFile: Function = function(file: FileDto): boolean { return true; }
    ){}
}
