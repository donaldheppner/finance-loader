import { Component, OnInit, Output, EventEmitter } from '@angular/core';
import { RuleViewModel } from '../rule/rule.component';
import { TransactionService } from '../../services/transaction.service';
import { Rule } from '../../models/rule';

@Component({
  selector: 'app-new-rule',
  templateUrl: './new-rule.component.html',
  styleUrls: ['./new-rule.component.scss']
})
export class NewRuleComponent implements OnInit {

  ngOnInit() {
    this.rule = new RuleViewModel(new Rule());
  }

  rule: RuleViewModel;

  @Output() onSave:EventEmitter<RuleViewModel> = new EventEmitter();

  constructor(private transactionService: TransactionService) { }

  showMatchingTransactions() {
    this.transactionService.getTransactionsForRule(this.rule).subscribe(txns => {
      this.rule.matchingTransactions = txns;
    });
  }

  onCreate() {
    this.onSave.emit(this.rule);
  }

  onCancelCreate() {
    this.reset();
  }

  reset() {
    this.rule = new RuleViewModel(new Rule());
  }
}
