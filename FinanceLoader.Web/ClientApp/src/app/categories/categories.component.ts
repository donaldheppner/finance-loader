import { Component, OnInit } from '@angular/core';

import { CategoryService } from '../shared/services/category.service';
import { Category } from '../shared/models/category';
import { environment } from '../../environments/environment';
import { FileUploader } from '../../../node_modules/ng2-file-upload';
import { FileService } from '../shared/services/file.service';

class CategoryViewModel extends Category {
  isEditEnabled = false;
  originalName = null;
  isDeleteEnabled = false;

  public constructor(init: Partial<CategoryViewModel>) {
    super();
    Object.assign(this, init);
    this.originalName = init.name;
  }
}

@Component({
  selector: 'app-categories',
  templateUrl: './categories.component.html',
  styleUrls: ['./categories.component.scss']
})
export class CategoriesComponent implements OnInit {

  categories: CategoryViewModel[];
  selectedCategory: CategoryViewModel;

  private uploadUrl = environment.serviceEndpoint + '/api/category';
  uploader: FileUploader = new FileUploader({ url: this.uploadUrl });

  constructor(private categoryService: CategoryService, private fileService: FileService) { }

  ngOnInit() {
    this.getCategories();
  }

  getCategories(): void {
    this.categoryService.getCategories().subscribe(categories =>
      this.categories = categories.map(category => new CategoryViewModel(category))
    );
  }

  onCreate(name: string): void {
    name = name.trim();
    if (!name) { return; }

    var category = new Category();
    category.name = name;
    this.categories.push(new CategoryViewModel(category));
    this.categoryService.createCategory(category).subscribe();
  }

  onEdit(category: CategoryViewModel): void {
    category.isEditEnabled = true;
  }

  onSave(category: CategoryViewModel): void {
    if (category.name != category.originalName) {
      this.categoryService.updateCategory(category, category.originalName).subscribe();
      category.originalName = category.name;
    }
    category.isEditEnabled = false;
  }

  onDelete(category: CategoryViewModel): void {
    this.categoryService.deleteCategory(category).subscribe(
      _ => this.categories.splice(this.categories.findIndex(c => c.name == category.name), 1));
  }

  onCancelEdit(category: CategoryViewModel): void {
    category.isEditEnabled = false;
    category.name = category.originalName;
  }

  onSelect(category: CategoryViewModel): void {
    this.selectedCategory = category;
  }

  downloadRules(): void {
    console.log('Download rules');
    this.fileService.downloadFile('api/category?$expand=rules', "rules.json").subscribe();
    console.log('Rules downloaded');
  }
}
