import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { FileUploadModule } from 'ng2-file-upload';

import { TransactionsRoutingModule } from './transactions-routing.module';
import { SharedModule } from '../shared/components/shared.module';
import { TransactionRootComponent } from './transaction-root.component';

@NgModule({
  imports: [
    CommonModule,
    TransactionsRoutingModule,
    FormsModule,
    SharedModule,
    FileUploadModule
  ],
  declarations: [TransactionRootComponent]
})
export class TransactionsModule { }
