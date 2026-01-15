import { Component, OnDestroy, OnInit } from '@angular/core';

import { interval, ReplaySubject} from 'rxjs';
import { takeUntil } from 'rxjs/operators';

import { ProgressBarService } from './progress-bar.service';

@Component({
    selector: 'progress-bar',
    templateUrl: './progress-bar.component.html',
    styleUrls: ['./progress-bar.component.css'],
    standalone: false
})
export class ProgressBarComponent implements OnInit, OnDestroy {
  constructor(protected progressBarService: ProgressBarService) {
    this.progressBarService.shoudlShowProgressBar.subscribe((interval) => {
       if (interval >= 0 && !this.showProgressBar) {
         this.progressValue = 10; this.showProgressBar = true; 
       }
    });

    const secondTick = this.progress.pipe(takeUntil(this.destroyed$));

    secondTick.subscribe(() => {
      if (this.showProgressBar) {
          if ((this.progressValue += 10) > 110) this.progressValue = 10;
      }
    });

    this.progressBarService.shouldHideProgressBar.subscribe(() => {
      this.showProgressBar = false;
    });
  }

  public  showProgressBar = false;
  public  progressValue   = 10;
  private destroyed$: ReplaySubject<boolean> = new ReplaySubject(1);
  private readonly progress = interval(100);

  ngOnInit() { /* NOP */ }

  ngOnDestroy() { this.destroyed$.next(true); this.destroyed$.complete(); }
}
