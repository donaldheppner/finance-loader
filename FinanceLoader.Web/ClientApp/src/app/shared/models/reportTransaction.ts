import { Transaction } from "./transaction";

export class ReportTransaction extends Transaction {
    category: string;
    tags: string[];
    matchedRuleId: string;
}
