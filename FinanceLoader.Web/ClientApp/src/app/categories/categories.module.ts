import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms'

import { CategoriesRoutingModule } from './categories-routing.module';
import { RuleComponent } from './rule/rule.component';
import { CategoriesComponent } from './categories.component';

@NgModule({
  imports: [
    CommonModule,
    CategoriesRoutingModule,
    FormsModule
  ],
  declarations: [RuleComponent, CategoriesComponent]
})
export class CategoriesModule { }
