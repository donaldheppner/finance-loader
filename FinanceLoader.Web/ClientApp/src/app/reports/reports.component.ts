import { Component, OnInit } from '@angular/core';
import { ReportService } from '../shared/services/report.service';
import { Report } from '../shared/models/report';
import { ReportTransaction } from '../shared/models/reportTransaction';
import { RuleConflict } from '../shared/models/ruleConflict';
import { ColumnSortedEvent } from '../shared/services/sortable-column.service';
import { TransactionService } from '../shared/services/transaction.service';
import { CategoryService } from '../shared/services/category.service';
import { Category } from '../shared/models/category';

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

  isConflictsExpanded: boolean = false;

  constructor(private transactionService: TransactionService, private categoryService: CategoryService, private reportService: ReportService) { }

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
    console.log(`Getting report`);

    this.report = []; // clear last report, if any
    this.reportService.getReport().subscribe(transactions =>
      transactions.map(t => this.report.push(new ReportTransactionViewModel(t)))
    );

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
}
