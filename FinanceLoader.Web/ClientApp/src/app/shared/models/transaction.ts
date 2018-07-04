export class Transaction {
    id: string;
    transactionDate: number;
    description: string;
    debit: number;
    credit: number;
    balance: number;
    isDeleted: boolean;
    category: string;
    categoryOverride: string;
    tags: string[];
    tagsOverride: string[];
    raw: string;
    source: string;
}
