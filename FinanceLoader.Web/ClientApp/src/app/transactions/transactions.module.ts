import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

import { TransactionsRoutingModule } from './transactions-routing.module';
import { TransactionsComponent } from './transactions.component';

@NgModule({
  imports: [
    CommonModule,
    TransactionsRoutingModule,
    FormsModule
  ],
  declarations: [TransactionsComponent]
})
export class TransactionsModule { }
