import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';

import { CategoriesRoutingModule } from './categories-routing.module';
import { CategoryListComponent } from './category-list/category-list.component';
import { PageHeaderModule } from './../../shared';

@NgModule({
  imports: [
    CommonModule,
    CategoriesRoutingModule,
    PageHeaderModule
  ],
  declarations: [CategoryListComponent]
})
export class CategoriesModule { }
