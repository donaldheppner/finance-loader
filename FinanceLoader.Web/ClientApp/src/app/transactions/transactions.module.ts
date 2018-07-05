import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

import { TransactionsRoutingModule } from './transactions-routing.module';
import { SharedModule } from '../shared/components/shared.module';

@NgModule({
  imports: [
    CommonModule,
    TransactionsRoutingModule,
    FormsModule,
    SharedModule
  ],
  declarations: []
})
export class TransactionsModule { }
