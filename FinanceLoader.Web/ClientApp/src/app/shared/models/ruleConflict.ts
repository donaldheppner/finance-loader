import { Transaction } from "./transaction";
import { Rule } from "./rule";

export class RuleConflict {
    transaction: Transaction;
    rules: Rule[];
}