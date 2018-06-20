import { Injectable } from '@angular/core';

import { Observable, of } from 'rxjs';

import { Rule } from '../models/rule';

const RULES: Rule[] = [
  { id: "01", category: "Gas", description: "Shell Gas", debit: { "min": 5, "max": 10, "value": 7 }, credit: { "min": 5, "max": null, "value": null }, balance: null, source: "Chase Credit", precedence: 1, tags: ["Auto"] },
  { id: "02", category: "Gas", description: "Exxon", debit: null, credit: null, balance: null, source: "Chase Credit", precedence: 1, tags: ["Auto"] },
  { id: "03", category: "Gas", description: "Sheetz", debit: null, credit: null, balance: null, source: "Chase Credit", precedence: 1, tags: ["Auto"] },
  { id: "04", category: "Gas", description: "Loves", debit: null, credit: null, balance: null, source: "Chase Credit", precedence: 1, tags: ["Auto"] },
  { id: "05", category: "Gas", description: "Flying J", debit: null, credit: null, balance: null, source: "Chase Credit", precedence: 1, tags: ["Auto"] },
  { id: "06", category: "Gas", description: "BP", debit: null, credit: null, balance: null, source: "Chase Credit", precedence: 1, tags: ["Auto"] },
  { id: "07", category: "Groceries", description: "Walmart", debit: null, credit: null, balance: null, source: "Chase Credit", precedence: 1, tags: [] },
  { id: "08", category: "Groceries", description: "Costco", debit: null, credit: null, balance: null, source: "Chase Credit", precedence: 1, tags: [] },
  { id: "09", category: "Groceries", description: "Harris Teeter", debit: null, credit: null, balance: null, source: "Chase Credit", precedence: 1, tags: [] }
];

@Injectable({
  providedIn: 'root'
})
export class RuleService {

  constructor() { }

  getRules(categoryName: string): Observable<Rule[]> {
    return of(RULES.filter(rule => rule.category === categoryName));
  }
}
