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

  get category(): Category { return this._category; }

  @Input()
  set category(value: Category) {
    if (value) {
      console.log('setting category to: ' + value.name);
      this._category = value;
    }
  }

  constructor(private ruleService: RuleService) { }

  ngOnInit() {
  }

}
