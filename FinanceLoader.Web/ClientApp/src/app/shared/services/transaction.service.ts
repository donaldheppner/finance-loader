import { Injectable } from '@angular/core';
import { Transaction } from '../models/transaction';
import { Observable, of } from 'rxjs';

const TRANSACTIONS: Transaction[] = [
  {
    id: "01", date: new Date("2018-06-19"), description: "Shell Gas", debit: 30.61, credit: null,
    balance: 10010.68, isDeleted: false, category: "Gas", categoryOverride: null, tags: ["Auto"], tagsOverride: null,
    raw: "RAW TRANSACTION", source: "Chase"
  },
  {
    id: "02", date: new Date("2018-06-26"), description: "Exxon", debit: 29.64, credit: null,
    balance: 10045.89, isDeleted: false, category: "Gas", categoryOverride: null, tags: ["Auto"], tagsOverride: null,
    raw: "RAW TRANSACTION", source: "Chase"
  },
  {
    id: "03", date: new Date("2018-07-12"), description: "BP", debit: 28.45, credit: null,
    balance: 10090.32, isDeleted: false, category: "Gas", categoryOverride: null, tags: ["Auto"], tagsOverride: null,
    raw: "RAW TRANSACTION", source: "Chase"
  },
  {
    id: "04", date: new Date("2018-06-20"), description: "Home Depot", debit: 334.97, credit: null,
    balance: 9056.12, isDeleted: false, category: "Hard Goods", categoryOverride: null, tags: ["Auto"], tagsOverride: null,
    raw: "RAW TRANSACTION", source: "Chase"
  },
  {
    id: "05", date: new Date("2018-06-20"), description: "Best Buy", debit: 135.69, credit: null,
    balance: 8790.12, isDeleted: false, category: "Hard Goods", categoryOverride: null, tags: ["Auto"], tagsOverride: null,
    raw: "RAW TRANSACTION", source: "Chase"
  }
];

@Injectable({
  providedIn: 'root'
})
export class TransactionService {

  constructor() { }

  getTransactions(): Observable<Transaction[]> {
    return of(TRANSACTIONS);
  }

}
