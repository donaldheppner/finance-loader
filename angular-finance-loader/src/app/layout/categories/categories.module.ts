import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';

import { CategoriesRoutingModule } from './categories-routing.module';
import { PageHeaderModule } from './../../shared';
import { RuleComponent } from './rule/rule.component';
import { CategoriesComponent } from './categories.component';

@NgModule({
  imports: [
    CommonModule,
    CategoriesRoutingModule,
    PageHeaderModule
  ],
  declarations: [RuleComponent, CategoriesComponent]
})
export class CategoriesModule { }
