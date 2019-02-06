import { Component, OnInit } from '@angular/core';
import { ReportService } from '../shared/services/report.service';
import { Report } from '../shared/models/report';
import { ReportTransaction } from '../shared/models/reportTransaction';
import { RuleConflict } from '../shared/models/ruleConflict';
import { ColumnSortedEvent } from '../shared/services/sortable-column.service';
import { TransactionService } from '../shared/services/transaction.service';
import { CategoryService } from '../shared/services/category.service';
import { Category } from '../shared/models/category';

class ReportViewModel extends Report {
  public constructor(init: Partial<ReportViewModel>) {
    super();
    Object.assign(this, init);
  }
}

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

  reports: ReportViewModel[];
  report: ReportTransaction[];
  conflicts: RuleConflict[]
  categories: string[];

  selectedReportId: string;
  isConflictsExpanded: boolean = false;

  constructor(private transactionService: TransactionService, private categoryService: CategoryService, private reportService: ReportService) { }

  ngOnInit() {
    this.getReports();
    this.getCategories();
  }

  getReports(): void {
    this.reportService.getReports().subscribe(reports =>
      this.reports = reports.map(r => new ReportViewModel(r))
    );
  }

  private getCategories() {
    this.categoryService.getCategories().subscribe((categories: Category[]) => this.categories = categories.map(c => c.name));
  }

  onTransactionsSorted(event: ColumnSortedEvent) {
    event.sort(this.report);
  }

  onGetReport(reportId: string): void {
    if (reportId) {
      console.log(`Getting report: ${reportId}`);

      this.report = []; // clear last report, if any
      this.reportService.getReport(reportId).subscribe(transactions =>
        transactions.map(t => this.report.push(new ReportTransactionViewModel(t)))
      );

      this.conflicts = [];  // clear last set of conflicts, if any
      this.reportService.getReportConflicts(reportId).subscribe(conflicts =>
        conflicts.map(c => this.conflicts.push(new RuleConflictViewModel(c)))
      );
    }
  }

  onDownloadReport(reportId: string): void {
    if (reportId) {
      this.reportService.downloadReport(reportId).subscribe();
      console.log(`Report downloaded: ${reportId}`);
    }
  }

  onGenerateReport(): void {
    this.reportService.generateReport().subscribe(report =>
      this.reports.push(report)
    );
  }

  onUpdateCategory(transaction: ReportTransactionViewModel) {
    this.transactionService.updateTransaction(transaction).subscribe(_ => transaction.categoryOverride = transaction.categoryOverride);
  }

  onCancelUpdateCategory(transaction: ReportTransactionViewModel) {
    transaction.categoryOverride = transaction.originalCategoryOverride;
  }
}
