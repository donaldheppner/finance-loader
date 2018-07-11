import { Component, OnInit } from '@angular/core';
import { FileUploader } from 'ng2-file-upload';

@Component({
  selector: 'app-transaction-root',
  templateUrl: './transaction-root.component.html',
  styleUrls: ['./transaction-root.component.scss']
})
export class TransactionRootComponent implements OnInit {

  public uploader: FileUploader = new FileUploader({ url: 'http://localhost' });
  public hasFileOver: boolean = false;


  constructor() { }

  ngOnInit() {
  }

  onFileOver(event: boolean) {
    this.hasFileOver = event;
  }

}
