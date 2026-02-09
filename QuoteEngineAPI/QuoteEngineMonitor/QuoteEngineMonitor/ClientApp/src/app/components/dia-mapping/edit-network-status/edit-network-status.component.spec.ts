import { ComponentFixture, TestBed } from '@angular/core/testing';

import { EditNetworkStatusComponent } from './edit-network-status.component';

describe('EditNetworkStatusComponent', () => {
  let component: EditNetworkStatusComponent;
  let fixture: ComponentFixture<EditNetworkStatusComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EditNetworkStatusComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(EditNetworkStatusComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
