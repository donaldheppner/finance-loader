import { Component, OnInit } from '@angular/core';
import { ReportService } from '../shared/services/report.service';
import { ReportTransaction } from '../shared/models/reportTransaction';
import { RuleConflict } from '../shared/models/ruleConflict';
import { ColumnSortedEvent } from '../shared/services/sortable-column.service';
import { TransactionService } from '../shared/services/transaction.service';
import { CategoryService } from '../shared/services/category.service';
import { Category } from '../shared/models/category';
import { QueryCondition, QueryFields, QueryOperators } from '../shared/models/queryCondition';

class ReportTransactionViewModel extends ReportTransaction {
  isUpdateCategoryEnabled: boolean = false;
  originalCategoryOverride: string;

  public constructor(init: Partial<ReportTransactionViewModel>) {
    super();
    Object.assign(this, init);
    this.originalCategoryOverride = init.categoryOverride;
  }

  get combinedCategory(): string {
    return [this.categoryOverride, this.category].join(' ');
  }
}

class RuleConflictViewModel extends RuleConflict {
  public constructor(init: Partial<RuleConflictViewModel>) {
    super();
    Object.assign(this, init);
  }
}

@Component({
  selector: 'app-reports',
  templateUrl: './reports.component.html',
  styleUrls: ['./reports.component.scss']
})
export class ReportsComponent implements OnInit {

  report: ReportTransactionViewModel[];
  conflicts: RuleConflict[]
  categories: string[];
  queryConditions: QueryCondition[];

  isConflictsExpanded: boolean = false;

  constructor(private transactionService: TransactionService, private categoryService: CategoryService, private reportService: ReportService) {
    this.queryConditions = [];    
  }

  ngOnInit() {
    this.getCategories();
    this.getReport();
  }

  private getCategories() {
    this.categoryService.getCategories().subscribe((categories: Category[]) => this.categories = categories.map(c => c.name));
  }

  onTransactionsSorted(event: ColumnSortedEvent) {
    event.sort(this.report);
  }

  getReport(): void {
    var ps = (length:number, number:number):string => {
      return number.toString().padStart(length, '0');
    };

    console.log(`Getting report`);

    this.report = []; // clear last report, if any

    var condition = new QueryCondition();
    condition.field = QueryFields.TransactionDate;
    condition.operator = QueryOperators.Gt;
    var date = new Date();
    date.setFullYear(date.getFullYear() - 1);
    condition.value = `${date.getFullYear()}${ps(2, date.getMonth() + 1)}${ps(2, date.getDate())}`

    this.reportService.queryTransactions([condition]).subscribe(transactions => {
      transactions.map(t => this.report.push(new ReportTransactionViewModel(t)));
      console.log('Transaction reports fetched');
    });

    this.conflicts = [];  // clear last set of conflicts, if any
    this.reportService.getReportConflicts().subscribe(conflicts =>
      conflicts.map(c => this.conflicts.push(new RuleConflictViewModel(c)))
    );
  }

  downloadReport(): void {
    this.reportService.downloadReport().subscribe();
    console.log('Report downloaded');
  }

  refreshReport(): void {
    this.reportService.generateReport().subscribe(_ => this.getReport());
  }

  onUpdateCategory(transaction: ReportTransactionViewModel) {
    this.transactionService.updateTransaction(transaction).subscribe(_ => transaction.categoryOverride = transaction.categoryOverride);
  }

  onCancelUpdateCategory(transaction: ReportTransactionViewModel) {
    transaction.categoryOverride = transaction.originalCategoryOverride;
  }

  search() {
    this.report = [];

    this.reportService.queryTransactions(this.queryConditions).subscribe(
      (transactions: ReportTransaction[]) => {
        transactions.map(t => this.report.push(new ReportTransactionViewModel(t)));
        console.log('Transaction report query complete');
      });
  }
}
