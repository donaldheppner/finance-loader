import { Component, OnInit } from '@angular/core';
import { FileUploader, FileItem, ParsedResponseHeaders } from 'ng2-file-upload';
import { ErrorMessage } from '../shared/models/errorMessage';
import { environment } from '../../environments/environment';
import { AuthService } from '../shared/services/auth.service';
import { TransactionService } from '../shared/services/transaction.service';
import { QueryCondition } from '../shared/models/queryCondition';
import { Transaction } from '../shared/models/transaction';

@Component({
  selector: 'app-transaction-root',
  templateUrl: './transaction-root.component.html',
  styleUrls: ['./transaction-root.component.scss']
})
export class TransactionRootComponent implements OnInit {

  private uploadUrl = environment.serviceEndpoint + '/api/transaction';
  uploader: FileUploader = new FileUploader({ url: this.uploadUrl });
  hasFileOver: boolean = false;

  queryConditions: QueryCondition[];
  transactions: Transaction[];

  constructor(private auth: AuthService, private transactionService: TransactionService) {
    this.queryConditions = [];
    this.transactions = [];
  }

  ngOnInit() {
    this.auth.getBearerToken().subscribe(token => this.uploader.authToken = token);

    // FileUploader.prototype.onAfterAddingFile = (file: FileItem) => {
    //   this.auth.getBearerToken().subscribe(token => file.headers[this.auth.authHeaderName] = token);
    // }

    (<any>FileItem).prototype.message = "";

    FileUploader.prototype.onErrorItem = (item: FileItem, response: string, status: number, headers: ParsedResponseHeaders) => {
      let message: ErrorMessage = JSON.parse(response);
      item['message'] = message.Message;
    }

    FileUploader.prototype.onCompleteItem = (item: FileItem, response: string, status: number, headers: ParsedResponseHeaders) => {
      if (status === 202 && !item['message']) {
        item['message'] = "File accepted";
      }
    }
  }

  onFileOver(event: boolean) {
    this.hasFileOver = event;
  }

  onDownloadTransactions() {
    this.transactionService.downloadTransactions().subscribe();
    console.log('Downloaded transactions');
  }

  search() {
    this.transactionService.queryTransactions(this.queryConditions).subscribe(
      (transactions: Transaction[]) => {
        this.transactions = transactions;
        console.log('Transaction query complete');
      });
  }
}