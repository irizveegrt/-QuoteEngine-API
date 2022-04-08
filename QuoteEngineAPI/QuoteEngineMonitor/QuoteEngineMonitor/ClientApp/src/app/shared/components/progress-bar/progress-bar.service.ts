import { Injectable } from '@angular/core';

import { BehaviorSubject, Subject } from 'rxjs';

@Injectable()
export class ProgressBarService {
    constructor() { /* NOP */ }

    private progressBarShow = new BehaviorSubject(-1);
    private progressBarHide = new Subject();

    public shoudlShowProgressBar = this.progressBarShow.asObservable();
    public shouldHideProgressBar = this.progressBarHide.asObservable();

    showProgressBar(interval:number) { if (interval >= 0) this.progressBarShow.next(interval); }

    hideProgressBar() { this.progressBarHide.next(null); }
}
