import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { KeyValuePair } from '../models/keyValuePair';
import { FileUploadResultDto } from '../models/fileUploadResultDto';
import { FileUploadHistoryDto } from '../models/fileUploadHistoryDto';
import { ComponentBaseService } from './component-base.service';

@Injectable()
export class FileUploadService extends ComponentBaseService {
  constructor(private _http: HttpClient) { super(); }

  upload(url:string, form: FormData): Observable<FileUploadResultDto> {
    return this._http.post<FileUploadResultDto>(url, form);
  }

  getUploadFailures(url:string): Observable<KeyValuePair<string, string>[]> {
    return this._http.post<KeyValuePair<string, string>[]>(url, {});
  }

  exportUploadFailedRecords(url:string): Observable<Blob> {
    return this._http.post(url,  {}, { responseType: 'blob' });
  }

  getUploadHistory(url:string): Observable<FileUploadHistoryDto[]> {
    return this._http.post<FileUploadHistoryDto[]>(url, {});
  }
}
