import { ValueRule } from './value-rule';

/** Used to categorize and tag a transaction */
export class Rule {
    id: string;

    /** Category this rule classifies the transaction as */
    category: string;

    /** RegEx for transaction description */
    description: string;

    /** RegEx for transaction source */
    source: string;

    debit: ValueRule;
    credit: ValueRule;
    balance: ValueRule;

    /** Determines which rule wins in a tie; lower number = more important */
    precedence: number;

    /** Tags to apply if the rule matches */
    tags: string[];
}
