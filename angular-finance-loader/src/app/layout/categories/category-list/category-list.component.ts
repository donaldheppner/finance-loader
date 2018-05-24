import { Component, OnInit } from '@angular/core';
import { routerTransition } from '../../../router.animations';
import { PageHeaderModule } from './../../../shared';

@Component({
  selector: 'app-category-list',
  templateUrl: './category-list.component.html',
  styleUrls: ['./category-list.component.scss'],
  animations: [routerTransition()]
})
export class CategoryListComponent implements OnInit {

  constructor() { }

  ngOnInit() {
  }

}
