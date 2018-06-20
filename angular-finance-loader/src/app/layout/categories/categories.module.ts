import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms'

import { CategoriesRoutingModule } from './categories-routing.module';
import { PageHeaderModule } from './../../shared';
import { RuleComponent } from './rule/rule.component';
import { CategoriesComponent } from './categories.component';
import { RuleEditComponent } from './rule/rule-edit.component';

@NgModule({
  imports: [
    CommonModule,
    CategoriesRoutingModule,
    PageHeaderModule,
    FormsModule
  ],
  declarations: [RuleComponent, CategoriesComponent, RuleEditComponent]
})
export class CategoriesModule { }
