import { TestBed } from '@angular/core/testing';

import { DiaMappingService } from './dia-mapping.service';

describe('DiaMappingService', () => {
  let service: DiaMappingService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(DiaMappingService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
