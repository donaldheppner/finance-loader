import { Component, OnInit, Input } from '@angular/core';
import { FieldType, QueryCondition, QueryField, QueryOperator } from '../../models/queryCondition';

class QueryConditionViewModel extends QueryCondition {
  availableOperators: QueryOperator[];
  fieldType: FieldType;

  onFieldSelect(field: QueryField) {
    this.availableOperators = this.getAvailableOperators(field);

    if (this.fieldType != field.type) {
      this.fieldType = field.type;
      this.value = "";
    }
  }

  private getAvailableOperators(field: QueryField): QueryOperator[] {
    if (field == null) return [];
    return field.type == FieldType.Number ? QueryField.NumberConstraints : QueryField.StringConstraints;
  }
}

@Component({
  selector: 'app-transaction-query',
  templateUrl: './transaction-query.component.html',
  styleUrls: ['./transaction-query.component.scss']
})
export class TransactionQueryComponent implements OnInit {
  FieldType = FieldType;  // allows the enum to be available to the component (html)

  @Input() queryConditions: QueryConditionViewModel[];

  get availableFields(): QueryField[] { return QueryCondition.QueryFields; }

  constructor() { }

  ngOnInit() {
    if(!this.queryConditions) {
      this.queryConditions = [];
    }
    if(this.queryConditions.length == 0) {
      this.queryConditions.push(new QueryConditionViewModel());
    }
  }

  removeCondition(condition: QueryConditionViewModel) {
    this.queryConditions.splice(this.queryConditions.indexOf(condition), 1);
    if (this.queryConditions.length == 0) this.queryConditions.push(new QueryConditionViewModel());
  }

  addCondition() {
    this.queryConditions.push(new QueryConditionViewModel());
  }
}
