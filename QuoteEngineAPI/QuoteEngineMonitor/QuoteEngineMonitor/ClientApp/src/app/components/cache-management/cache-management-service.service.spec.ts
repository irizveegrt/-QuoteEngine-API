import { TestBed } from '@angular/core/testing';

import { CacheManagementServiceService } from './cache-management-service.service';

describe('CacheManagementServiceService', () => {
  let service: CacheManagementServiceService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(CacheManagementServiceService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
