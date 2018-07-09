import { ValueRule } from './value-rule';

/** Used to categorize and tag a transaction */
export class Rule {
    id: string;

    /** Category this rule classifies the transaction as */
    category: string;

    /** RegEx for transaction description */
    description: string;

    /** RegEx for transaction description (not match) */
    notDescription: string;

    /** RegEx for transaction source */
    source: string;

    debit: ValueRule;
    credit: ValueRule;
    balance: ValueRule;

    /** Determines which rule wins in a tie; lower number = more important */
    precedence: number = 1;

    /** Tags to apply if the rule matches */
    tags: string[];

    public equals(rule: Rule): boolean {
        return rule != null &&
            rule.id === this.id &&
            rule.category === this.category &&
            rule.description === this.description &&
            rule.notDescription === this.notDescription &&
            rule.source === this.source &&
            this.valueEquals(rule.debit, this.debit) &&
            this.valueEquals(rule.credit, this.credit) &&
            this.valueEquals(rule.balance, this.balance) &&
            rule.precedence == this.precedence;
    }

    private valueEquals(one: ValueRule, two: ValueRule) {
        return one === two ||
            (one != null && two != null && one.Equals(two));
    }
}
