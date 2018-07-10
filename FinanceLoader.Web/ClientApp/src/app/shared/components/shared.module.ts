import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TransactionsComponent } from './transactions/transactions.component';
import { FormsModule } from '@angular/forms';
import { SortableColumnComponent } from './sortable-column/sortable-column.component'
import { SortableTableDirective } from '../directives/sortable-table.directive';


@NgModule({
  imports: [
    CommonModule,
    FormsModule
  ],
  declarations: [
    TransactionsComponent,
    SortableColumnComponent,
    SortableTableDirective
  ],
  exports: [
    TransactionsComponent,
    SortableColumnComponent,
    SortableTableDirective
  ]
})
export class SharedModule { }
