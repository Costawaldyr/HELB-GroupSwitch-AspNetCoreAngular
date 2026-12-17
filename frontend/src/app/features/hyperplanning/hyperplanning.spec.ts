import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Hyperplanning } from './hyperplanning';

describe('Hyperplanning', () => {
  let component: Hyperplanning;
  let fixture: ComponentFixture<Hyperplanning>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Hyperplanning],
    }).compileComponents();

    fixture = TestBed.createComponent(Hyperplanning);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
