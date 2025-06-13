import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ConnectBaseVendorEditComponent } from './connect-base-vendor-edit.component';

describe('ConnectBaseVendorEditComponent', () => {
  let component: ConnectBaseVendorEditComponent;
  let fixture: ComponentFixture<ConnectBaseVendorEditComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [ ConnectBaseVendorEditComponent ]
    })
    .compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(ConnectBaseVendorEditComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
