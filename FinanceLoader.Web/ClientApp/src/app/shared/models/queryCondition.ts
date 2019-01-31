export class QueryOperator {
    operator: string;
    displayName: string;

    constructor(operator: string, displayName: string) {
        this.operator = operator;
        this.displayName = displayName;
    }
}

export enum FieldType { Text, Number }

export class QueryOperators {
    public static readonly Eq = new QueryOperator('eq', '=');
    public static readonly Gt = new QueryOperator('gt', '>');
    public static readonly Ge = new QueryOperator('ge', '>=');
    public static readonly Lt = new QueryOperator('lt', '<');
    public static readonly Le = new QueryOperator('le', '<=');
    public static readonly Ne = new QueryOperator('ne', '!=');

    public static readonly StartsWith = new QueryOperator('startswith', 'Starts With');
    public static readonly EndsWith = new QueryOperator('endswith', 'Ends With');
    public static readonly Contains = new QueryOperator('contains', 'Contains');
}

export class QueryField {
    type: FieldType;
    fieldName: string;
    displayName: string;

    public static readonly NumberConstraints: QueryOperator[] = [ 
        QueryOperators.Eq, QueryOperators.Gt, QueryOperators.Ge, QueryOperators.Lt, QueryOperators.Le, QueryOperators.Ne        
    ];

    public static readonly StringConstraints: QueryOperator[] = [
        QueryOperators.StartsWith, QueryOperators.EndsWith, QueryOperators.Contains
    ];

    constructor(type: FieldType, fieldName: string, displayName?: string) {
        this.type = type;
        this.fieldName = fieldName;
        this.displayName = displayName == null ? fieldName : displayName;
    }
}

export class QueryFields {
    public static readonly Description = new QueryField(FieldType.Text, 'Description');
    public static readonly TransactionDate = new QueryField(FieldType.Number, 'TransactionDate', 'Transaction Date');
    public static readonly Debit = new QueryField(FieldType.Number, 'Debit');
    public static readonly Credit = new QueryField(FieldType.Number, 'Credit');
}

export class QueryCondition {
    public static readonly QueryFields: QueryField[] = [
        QueryFields.Description,
        QueryFields.TransactionDate,
        QueryFields.Debit,
        QueryFields.Credit,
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
