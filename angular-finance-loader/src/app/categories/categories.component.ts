import { Component, OnInit } from '@angular/core';

@Component({
  selector: 'app-categories',
  templateUrl: './categories.component.html',
  styleUrls: ['./categories.component.css']
})
export class CategoriesComponent implements OnInit {

  categories: string[] = [
    'Auto',
    'Cable',
    'Cell',
    'Entertainment',
    'Electricity',
    'Gas',
    'Groceries'
  ];

  constructor() { }

  ngOnInit() {
  }

}
