import { Directive, Output, EventEmitter } from '@angular/core';
import { Subscription } from 'rxjs';
import { SortableColumnService } from '../services/sortable-column.service';

@Directive({
  selector: '[sortable-table]'
})
export class SortableTableDirective {

  constructor(private sortService: SortableColumnService) { }

  @Output()
  sorted = new EventEmitter();

  private columnSortedSubscription: Subscription;

  ngOnInit() {
    // subscribe to sort changes so we emit and event for this data table
    this.columnSortedSubscription = this.sortService.columnSorted$.subscribe(event => {
      this.sorted.emit(event);
    });
  }

  ngOnDestroy() {
    this.columnSortedSubscription.unsubscribe();
  }
}
