import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms'

import { CategoriesRoutingModule } from './categories-routing.module';
import { RuleComponent } from './rule/rule.component';
import { CategoriesComponent } from './categories.component';
import { SharedModule } from '../shared/components/shared.module';

@NgModule({
  imports: [
    CommonModule,
    CategoriesRoutingModule,
    FormsModule,
    SharedModule
  ],
  declarations: [RuleComponent, CategoriesComponent]
})
export class CategoriesModule { }
