import { Component, OnInit, Input, EventEmitter, OnDestroy, HostListener } from '@angular/core';
import { SortableColumnService } from '../../services/sortable-column.service';
import { Subscription } from 'rxjs';

// sortable column as described: http://carbonatethis.com/sort-table-columns-with-angular-and-typescript/
// source code: https://plnkr.co/edit/DITVzCSqHHB1uNrTxFit?p=preview

@Component({
  selector: '[sortable-column]',
  templateUrl: './sortable-column.component.html',
  styleUrls: ['./sortable-column.component.scss']
})
export class SortableColumnComponent implements OnInit {

  constructor(private sortableColumnService: SortableColumnService) { }

  @Input('sortable-column')
  columnName: string;

  @Input('sort-direction')
  sortDirection: string = '';

  @HostListener('click')
  sort() {
    this.sortDirection = this.sortDirection === 'asc' ? 'desc' : 'asc';
    this.sortableColumnService.columnSorted({ sortColumn: this.columnName, sortDirection: this.sortDirection });
  }

  private columnSortedSubscription: Subscription;

  ngOnInit() {
    // subscribe to sort changes so we can react when other columns are sorted
    this.columnSortedSubscription = this.sortableColumnService.columnSorted$.subscribe(event => {
      // reset this column's sort direction to hide the sort icons
      if (this.columnName != event.sortColumn) {
        this.sortDirection = '';
      }
    });
  }

  ngOnDestroy() {
    this.columnSortedSubscription.unsubscribe();
  }

}
