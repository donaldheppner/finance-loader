import { Injectable } from '@angular/core';

import { Observable, of } from 'rxjs';

import { Category } from '../models/category';

const CATEGORIES: Category[] = [
  { name: "Gas" },
  { name: "Groceries" },
  { name: "Hard Goods" },
  { name: "Restaurants" },
  { name: "Content" },
  { name: "Internet" },
  { name: "Auto" },
  { name: "Natural Gas" }
];

@Injectable({
  providedIn: 'root'
})
export class CategoryService {

  constructor() { }

  getCategories(): Observable<Category[]> {
    return of(CATEGORIES);
  }
}
