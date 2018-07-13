import { Component, OnInit } from '@angular/core';
import { FileUploader, FileItem, ParsedResponseHeaders } from 'ng2-file-upload';
import { ErrorMessage } from '../shared/models/errorMessage';
import { environment } from '../../environments/environment';

@Component({
  selector: 'app-transaction-root',
  templateUrl: './transaction-root.component.html',
  styleUrls: ['./transaction-root.component.scss']
})
export class TransactionRootComponent implements OnInit {

  private uploadUrl = environment.serviceEndpoint + '/api/transaction';
  uploader: FileUploader = new FileUploader({ url: this.uploadUrl });
  hasFileOver: boolean = false;

  constructor() { }

  ngOnInit() {
    FileUploader.prototype.onAfterAddingFile = (file: FileItem)=> {
      file.withCredentials = false; // TODO: avoids CORS issues, may not work at all in production
    }

    (<any>FileItem).prototype.message = "";

    FileUploader.prototype.onErrorItem = (item: FileItem, response: string, status: number, headers: ParsedResponseHeaders) => {
      let message: ErrorMessage = JSON.parse(response);
      item['message'] = message.Message;
    }

    FileUploader.prototype.onCompleteItem = (item: FileItem, response: string, status: number, headers: ParsedResponseHeaders) => {
      if(status === 202 && !item['message']) {
        item['message'] = "File accepted";
      }
    }
  }

  onFileOver(event: boolean) {
    this.hasFileOver = event;
  }
}
