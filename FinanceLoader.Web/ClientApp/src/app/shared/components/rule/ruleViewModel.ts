import { Rule } from "../../models/rule";
import { Transaction } from "../../models/transaction";
import { ValueRule } from "../../models/value-rule";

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