import { Component, OnInit, Input } from '@angular/core';

import { Category } from '../../../shared/models/category';
import { Rule } from '../../../shared/models/rule';

import { RuleService } from '../../../shared/services/rule.service';

@Component({
  selector: 'app-rule',
  templateUrl: './rule.component.html',
  styleUrls: ['./rule.component.scss']
})
export class RuleComponent implements OnInit {
  private _category: Category;

  //rule: Rule;
  rules: Rule[];

  get diagnostic() { return JSON.stringify(this.rules); }

  get category(): Category { return this._category; }

  @Input()
  set category(value: Category) {
    if (value) {
      console.log('setting category to: ' + value.name);
      this._category = value;
      this.updateRules(value);
    }
  }

  constructor(private ruleService: RuleService) { }

  ngOnInit() {
  }

  updateRules(category: Category): void {
    this.ruleService.getRules(category.name).subscribe(rules => {
      this.rules = rules;
      // if (rules != null && rules.length > 0) {
      //   this.rule = rules[0]
      // } else {
      //   this.rule = new Rule();
      // }
    });
    console.log('rules updated');
  }

}
