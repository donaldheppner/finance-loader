export class QueryOperator {
    operator: string;
    displayName: string;

    constructor(operator: string, displayName: string) {
        this.operator = operator;
        this.displayName = displayName;
    }
}

export enum FieldType { Text, Number }

export class QueryField {
    type: FieldType;
    fieldName: string;
    displayName: string;

    public static readonly NumberConstraints: QueryOperator[] = [
        new QueryOperator('eq', '='),
        new QueryOperator('gt', '>'),
        new QueryOperator('ge', '>='),
        new QueryOperator('lt', '<'),
        new QueryOperator('le', '<='),
        new QueryOperator('ne', '!=')
    ];

    public static readonly StringConstraints: QueryOperator[] = [
        new QueryOperator('startswith', 'Starts With'),
        new QueryOperator('endswith', 'Ends With'),
        new QueryOperator('contains', 'Contains')
    ];

    constructor(type: FieldType, fieldName: string, displayName?: string) {
        this.type = type;
        this.fieldName = fieldName;
        this.displayName = displayName == null ? fieldName : displayName;
    }
}

export class QueryCondition {
    public static readonly QueryFields: QueryField[] = [
        new QueryField(FieldType.Text, 'Description'),
        new QueryField(FieldType.Number, 'TransactionDate', 'Transaction Date'),
        new QueryField(FieldType.Number, 'Debit'),
        new QueryField(FieldType.Number, 'Credit')
    ];

    field: QueryField;
    operator: QueryOperator;
    value: string;

    public createCondition(): string {
        return `${this.field.fieldName} ${this.operator.operator} ${this.value}`;
    }

    public static aggregateConditions(conditions: QueryCondition[]): string {
        return conditions.map(q => q.createCondition()).join(' and ');
    }
}
