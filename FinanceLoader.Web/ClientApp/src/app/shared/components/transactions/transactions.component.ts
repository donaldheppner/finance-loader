import { Component, OnInit, Input } from '@angular/core';
import { TransactionService } from '../../services/transaction.service';
import { Transaction } from '../../models/transaction';
import { CategoryService } from '../../services/category.service';
import { Category } from '../../models/category';
import { ColumnSortedEvent } from '../../services/sortable-column.service';
import { QueryFields, QueryCondition, QueryOperators } from '../../models/queryCondition';

class TransactionViewModel extends Transaction {
  public constructor(init: Partial<TransactionViewModel>) {
    super();
    Object.assign(this, init);
    this.originalCategoryOverride = init.categoryOverride;
    this.originalTagsOverride = init.tagsOverride;
  }

  isUpdateCategoryEnabled: boolean = false;
  isUpdateTagsEnabled: boolean = false;

  originalCategoryOverride: string;
  originalTagsOverride: string[];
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
  categories: string[];

  get hasTransactions(): boolean {
    return this.txns && this.txns.length > 0;
  }

  constructor(private transactionService: TransactionService, private categoryService: CategoryService) { }

  ngOnInit() {
    if (!this._transactions || this._transactions.length == 0) {
      this.getTransactions();
    }
    this.getCategories();
  }

  private padStart(length:number, number:number):string {
    return number.toString().padStart(length, '0');
  }

  private getTransactions() {
    var condition = new QueryCondition();
    condition.field = QueryFields.TransactionDate;
    condition.operator = QueryOperators.Gt;
    var date = new Date();
    date.setFullYear(date.getFullYear() - 1);
    condition.value = `${date.getFullYear()}${this.padStart(2, date.getMonth() + 1)}${this.padStart(2, date.getDate())}`

    this.transactionService.queryTransactions([condition]).subscribe(
      (transactions: Transaction[]) => {
        this.txns = transactions.map(t => new TransactionViewModel(t));
        this._transactions = transactions;
        console.log('Transactions fetched');
      });
  }

  private getCategories() {
    this.categoryService.getCategories().subscribe((categories: Category[]) => this.categories = categories.map(c => c.name));
  }

  onSorted(event: ColumnSortedEvent) {
    event.sort(this.txns);
  }

  onUpdateCategory(transaction: TransactionViewModel) {
    this.transactionService.updateTransaction(transaction).subscribe(_ => transaction.originalCategoryOverride = transaction.categoryOverride);
  }

  onCancelUpdateCategory(transaction: TransactionViewModel) {
    transaction.categoryOverride = transaction.originalCategoryOverride;
  }

  onAddTag(transaction: TransactionViewModel, tag: string) {
    if (transaction.tagsOverride) transaction.tagsOverride.push(tag);
    else transaction.tagsOverride = [tag];

    transaction.isUpdateTagsEnabled = false;

    this.transactionService.updateTransaction(transaction).subscribe(_ => transaction.originalTagsOverride = transaction.tagsOverride);
  }

  onDeleteTag(transaction: TransactionViewModel, tag: string) {
    transaction.tagsOverride.splice(transaction.tagsOverride.indexOf(tag), 1);
    this.transactionService.updateTransaction(transaction).subscribe(_ => transaction.originalTagsOverride = transaction.tagsOverride);
  }
}
