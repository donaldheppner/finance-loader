import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';

import { CategoriesRoutingModule } from './categories-routing.module';
import { CategoryListComponent } from './category-list/category-list.component';
import { PageHeaderModule } from './../../shared';
import { RuleComponent } from './rule/rule.component';

@NgModule({
  imports: [
    CommonModule,
    CategoriesRoutingModule,
    PageHeaderModule
  ],
  declarations: [CategoryListComponent, RuleComponent]
})
export class CategoriesModule { }
