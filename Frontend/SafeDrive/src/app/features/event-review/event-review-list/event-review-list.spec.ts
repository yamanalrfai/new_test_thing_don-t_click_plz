import { ComponentFixture, TestBed } from '@angular/core/testing';
import { EventReviewList } from './event-review-list';

describe('EventReviewList', () => {
  let component: EventReviewList;
  let fixture: ComponentFixture<EventReviewList>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EventReviewList]
    })
      .compileComponents();

    fixture = TestBed.createComponent(EventReviewList);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
