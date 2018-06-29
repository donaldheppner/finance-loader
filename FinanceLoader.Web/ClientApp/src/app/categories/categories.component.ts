import { Component, OnInit } from '@angular/core';
import { routerTransition } from '../router.animations';

import { CategoryService } from '../shared/services/category.service';
import { Category } from '../shared/models/category';

class CategoryViewModel extends Category {
  isEditEnabled = false;

  public constructor(init: Partial<CategoryViewModel>) {
    super();
    Object.assign(this, init);
  }


}

@Component({
  selector: 'app-categories',
  templateUrl: './categories.component.html',
  styleUrls: ['./categories.component.scss'],
  animations: [routerTransition()]
})
export class CategoriesComponent implements OnInit {

  categories: CategoryViewModel[];
  selectedCategory: CategoryViewModel;

  constructor(private categoryService: CategoryService) { }

  ngOnInit() {
    this.getCategories();
  }

  getCategories(): void {
    this.categoryService.getCategories().subscribe(categories =>
      this.categories = categories.map(category => new CategoryViewModel(category))
    );
  }

  addCategory(name: string): void {
    name = name.trim();
    if (!name) { return; }

    var category = new Category();
    category.name = name;
    this.categories.push(new CategoryViewModel(category));
    this.categoryService.addCategory(category).subscribe();
  }

  editCategory(category: CategoryViewModel): void {
    category.isEditEnabled = true;
  }

  onSelect(category: CategoryViewModel): void {
    this.selectedCategory = category;
  }

}
