import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TransactionsComponent } from './transactions/transactions.component';
import { FormsModule } from '@angular/forms';
import { SortableColumnComponent } from './sortable-column/sortable-column.component'
import { SortableTableDirective } from '../directives/sortable-table.directive';
import { RuleComponent } from './rule/rule.component';
import { TransactionQueryComponent } from './transaction-query/transaction-query.component';
import { NewRuleComponent } from './new-rule/new-rule.component';

@NgModule({
  imports: [
    CommonModule,
    FormsModule
  ],
  declarations: [
    TransactionsComponent,
    SortableColumnComponent,
    SortableTableDirective,
    RuleComponent,
    TransactionQueryComponent,
    NewRuleComponent
  ],
  exports: [
    TransactionsComponent,
    SortableColumnComponent,
    SortableTableDirective,
    RuleComponent,
    TransactionQueryComponent,
    NewRuleComponent
  ]
})
export class SharedModule { }
