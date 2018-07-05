import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TransactionsComponent } from './transactions/transactions.component';
import { FormsModule } from '@angular/forms'


@NgModule({
  imports: [
    CommonModule,
    FormsModule
  ],
  declarations: [
    TransactionsComponent
  ],
  exports: [
    TransactionsComponent
  ]
})
export class SharedModule { }
