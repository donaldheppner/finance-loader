import { Component, OnInit, Input } from '@angular/core';
import { TransactionService } from '../../services/transaction.service';
import { Transaction } from '../../models/transaction';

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

  private _transactions: Transaction[];

  @Input()
  set transactions(value: Transaction[]) {
    this.txns = value.map(t => new TransactionViewModel(t));
    this._transactions = value;
  }

  txns: TransactionViewModel[];

  constructor(private transactionService: TransactionService) { }

  ngOnInit() {
    if(!this._transactions)
    {
      this.getTransactions();
    }
  }

  private getTransactions() {
    this.transactionService.getTransactions().subscribe(
      (transactions: Transaction[]) => {
        this.txns = transactions.map(t=> new TransactionViewModel(t));
        this._transactions = transactions;
        console.log('Transactions fetched');
      });
  }
}
