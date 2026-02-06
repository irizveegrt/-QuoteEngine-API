import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DiaMappingComponent } from './dia-mapping.component';

describe('DiaMappingComponent', () => {
  let component: DiaMappingComponent;
  let fixture: ComponentFixture<DiaMappingComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DiaMappingComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(DiaMappingComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
