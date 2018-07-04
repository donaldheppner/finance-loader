import { Component, OnInit } from '@angular/core';
import { TransactionService } from '../shared/services/transaction.service';
import { Transaction } from '../shared/models/transaction';

class TransactionViewModel extends Transaction {
  public constructor(init: Partial<TransactionViewModel>) {
    super();
    Object.assign(this, init);
  }
}

@Component({
  selector: 'app-transactions',
  templateUrl: './transactions.component.html',
  styleUrls: ['./transactions.component.scss']
})
export class TransactionsComponent implements OnInit {

  transactions: TransactionViewModel[];
  private fetchedTransactions: Transaction[];

  constructor(private transactionService: TransactionService) { }

  ngOnInit() {
    this.getTransactions();
  }

  private getTransactions() {
    this.transactionService.getTransactions().subscribe(
      (transactions: Transaction[]) => {
        this.transactions = transactions.map(t=> new TransactionViewModel(t));
        this.fetchedTransactions = transactions;
        console.log('Transactions fetched');
      });
  }
}
