import { Injectable } from '@angular/core';
import { Subject } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class SortableColumnService {

  constructor() { }

  private columnSortedSource = new Subject<ColumnSortedEvent>();

  columnSorted$ = this.columnSortedSource.asObservable();

  columnSorted(event: ColumnSortedEvent) {
    this.columnSortedSource.next(event);
  }
}

export class ColumnSortedEvent {
  column: string;
  direction: string;

  constructor(column: string, direction: string) {
    this.column = column;
    this.direction = direction;
  }

  public sort(arr: any[]) {
    arr.sort((a, b) => {
      let dir = this.direction === 'desc' ? 1 : -1;
      return (a[this.column] < b[this.column]) ? dir : -dir;
    });
  }
}