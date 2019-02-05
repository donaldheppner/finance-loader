import { Component, OnInit, Input, ViewChild } from '@angular/core';

import { Category } from '../../models/category';
import { Rule } from '../../models/rule';
import { Transaction } from '../../models/transaction';
import { ValueRule } from '../../models/value-rule';

import { RuleService } from '../../services/rule.service';
import { TransactionService } from '../../services/transaction.service';
import { NewRuleComponent } from '../new-rule/new-rule.component';

export class RuleViewModel extends Rule {

  readonly minRegex: RegExp = /(-?\d+(\.\d{0,2})?)\s*<\s*x/;   // 5.00 < x
  readonly maxRegex: RegExp = /x\s*<\s*(-?\d+(\.\d{0,2})?)/;   // x < 5.00
  readonly valueRegex: RegExp = /x\s*=\s*(-?\d+(\.\d{0,2})?)/; // x = 5.00

  public constructor(init: Partial<RuleViewModel>) {
    super();
    Object.assign(this, init);
    this.originalTags = init.tags;
  }

  isEditEnabled: boolean = false;
  matchingTransactions: Transaction[];
  isUpdateTagsEnabled: boolean = false;
  originalTags: string[];

  get creditDisplayString(): string {
    return this.getValueDisplayString(this.credit);
  }
  set creditDisplayString(value: string) {
    this.credit = this.getValueFromDisplayString(value);
  }

  get debitDisplayString(): string {
    return this.getValueDisplayString(this.debit);
  }
  set debitDisplayString(value: string) {
    this.debit = this.getValueFromDisplayString(value);
  }

  private getValueDisplayString(value: ValueRule): string {
    let result: string = "";

    if (value) {
      if (value.min || value.max) {
        if (value.min) {
          result = value.min + " < x";
        }
        if (value.max) {
          if (result.length == 0) { result = "x"; }
          result += " < " + value.max;
        }
      }
      else if (value.value) {
        result = "x = " + value.value;
      }
    }

    return result;
  }

  private getValueFromDisplayString(value: string): ValueRule {
    let result: ValueRule;

    if (value) {
      result = new ValueRule;
      if (this.minRegex.test(value)) {
        result.min = +this.minRegex.exec(value)[1];      // grab first capture
      }
      if (this.maxRegex.test(value)) {
        result.max = +this.maxRegex.exec(value)[1];
      }
      if (this.valueRegex.test(value)) {
        result.value = +this.valueRegex.exec(value)[1];
      }
    }

    return result;
  }
}

@Component({
  selector: 'app-rule',
  templateUrl: './rule.component.html',
  styleUrls: ['./rule.component.scss']
})
export class RuleComponent implements OnInit {
  private _category: Category;
  private _fetchedRules: Rule[];

  rules: RuleViewModel[] = [];
  editingRule: RuleViewModel;

  isNewRuleEnabled: boolean = false;
  @ViewChild(NewRuleComponent) newRuleView: NewRuleComponent;

  get diagnostic() { return JSON.stringify(this.rules); }

  get category(): Category { return this._category; }

  @Input()isNewRuleAllowed: boolean = true;

  @Input() isCategoryIncluded: boolean = false;
  get numberOfColumns(): number {
    return this.isCategoryIncluded ? 8 : 7;
  }

  @Input()
  set category(value: Category) {
    if (value) {
      console.log('setting category to: ' + value.name);
      this._category = value;
      this.getRules(value);
    }
  }

  @Input()
  set data(value: Rule[]) {
    this.loadRules(value);
  }

  constructor(private ruleService: RuleService, private transactionService: TransactionService) { }

  private getRules(category: Category): void {
    this.ruleService.getRules(category.name).subscribe(rules => {
      this.loadRules(rules);
    });
    console.log('rules fetched');
  }

  private loadRules(rules: Rule[]) {
    this.rules = rules.map(rule => new RuleViewModel(rule)).sort((a, b)=>a.description.localeCompare(b.description));
    this._fetchedRules = rules;
}

  private restoreRule(rule: RuleViewModel) {
    let fetchedIndex = this._fetchedRules.findIndex(r => r.id === rule.id);
    let index = this.rules.findIndex(r => r.id === rule.id);
    if (fetchedIndex >= 0 && index >= 0) {
      this.rules[index] = new RuleViewModel(this._fetchedRules[fetchedIndex]);  // also sets editable to false
    }
  }

  private getFetchedRule(rule: Rule) {
    let i = this._fetchedRules.findIndex(r => r.id === rule.id);
    if (i >= 0) {
      return this._fetchedRules[i];
    }
    else return null;
  }

  private updateFetchedRule(rule: RuleViewModel) {
    let fetchedIndex = this._fetchedRules.findIndex(r => r.id === rule.id);
    let index = this.rules.findIndex(r => r.id === rule.id);
    if (fetchedIndex >= 0 && index >= 0) {
      this._fetchedRules[index] = rule;
    }
  }

  ngOnInit() {
  }

  onEdit(rule: RuleViewModel) {
    if (this.editingRule) {
      this.restoreRule(this.editingRule);
    }
    rule.isEditEnabled = true;
    this.editingRule = rule;
  }

  onCancel(rule: RuleViewModel) {
    this.restoreRule(rule);
  }

  onSave(rule: RuleViewModel) {
    if (!rule.equals(this.getFetchedRule(rule))) {
      this.ruleService.updateRule(rule).subscribe();
      this.updateFetchedRule(rule);
    }

    rule.isEditEnabled = false;
  }

  onCreate(rule: RuleViewModel) {
    console.log("Creating new rule")
    rule.category = this._category.name;
    if (!rule.equals(this.getFetchedRule(rule))) {
      this.ruleService.createRule(rule).subscribe((r: Rule) => {
        this._fetchedRules.push(r);
        this.rules.push(new RuleViewModel(r))
        this.newRuleView.reset();
        this.isNewRuleEnabled = false;
      });
    }

    rule.isEditEnabled = false;
  }

  onDelete(rule: RuleViewModel) {
    this.ruleService.deleteRule(rule).subscribe(
      _ => this.rules.splice(this.rules.findIndex(r => r.id == rule.id), 1));
  }

  showMatchingTransactions(rule: RuleViewModel) {
    this.transactionService.getTransactionsForRule(rule).subscribe(txns => {
      rule.matchingTransactions = txns;
    });
  }

  onAddTag(rule: RuleViewModel, tag: string) {
    if (rule.tags) rule.tags.push(tag);
    else rule.tags = [tag];

    rule.isUpdateTagsEnabled = false;

    this.ruleService.updateRule(rule).subscribe(_ => rule.originalTags = rule.tags);
  }

  onDeleteTag(rule: RuleViewModel, tag: string) {
    rule.tags.splice(rule.tags.indexOf(tag), 1);
    this.ruleService.updateRule(rule).subscribe(_ => rule.originalTags = rule.tags);
  }

  hideMatchingTransactions(rule: RuleViewModel) {
    rule.matchingTransactions = null;
  }
}
