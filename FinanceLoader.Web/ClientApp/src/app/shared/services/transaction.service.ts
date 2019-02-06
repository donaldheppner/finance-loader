import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';

import { Observable, of } from 'rxjs';
import { catchError, map, tap } from 'rxjs/operators';

import { Transaction } from '../models/transaction';
import { environment } from '../../../environments/environment';
import { Rule } from '../models/rule';
import { FileService } from './file.service';
import { QueryCondition } from '../models/queryCondition';

const httpOptions = {
  headers: new HttpHeaders({ 'Content-Type': 'application/json' })
};

class TransactionOverrides {

  constructor(category: string, tags: string[]) {
    this.category = category;
    this.tags = tags;
  }

  category: string;
  tags: string[];
}

@Injectable({
  providedIn: 'root'
})
export class TransactionService {

  private url = environment.serviceEndpoint + '/api/transaction';

  constructor(private http: HttpClient, private fileService: FileService) { }

  getTransactions(): Observable<Transaction[]> {
    console.log('Getting all tranasctions');
    return this.http.get<Transaction[]>(this.url).pipe(
      tap(_ => console.log('fetched transactions')),
      catchError(this.handleError('getTransactions', []))
    );
  }

  downloadTransactions(): Observable<any> {
    console.log('Downloading transactions');
    return this.fileService.downloadFile('/api/transaction', 'allTransactions.json');
  }

  getTransactionsForRule(rule: Rule): Observable<Transaction[]> {
    console.log('Getting tranasctions for rule');
    return this.http.post<Transaction[]>(this.url + '/testRule', rule, httpOptions).pipe(
      tap(_ => console.log('fetched transactions for rule')),
      catchError(this.handleError('getTransactionsForRule', []))
    );
  }

  updateTransaction(transaction: Transaction): Observable<any> {
    console.log(`Updating overrides for transaction ${transaction.id}`);
    let overrides = new TransactionOverrides(transaction.categoryOverride, transaction.tagsOverride);
    return this.http.put<Transaction[]>(this.url + '/' + encodeURIComponent(transaction.id), overrides, httpOptions).pipe(
      tap(_ => console.log('updated transaction overrides')),
      catchError(this.handleError('updateTransaction', []))
    );
  }

  searchTransactions(rule: Rule): Observable<Transaction[]> {
    console.log('Getting tranasctions for rule');
    return this.http.post<Transaction[]>(this.url + '/testRule', rule, httpOptions).pipe(
      tap(_ => console.log('fetched transactions for rule')),
      catchError(this.handleError('getTransactionsForRule', []))
    );
  }  

  queryTransactions(queryConditions: QueryCondition[]): Observable<Transaction[]> {
    console.log('Getting tranasctions for query conditions');
    var condition = QueryCondition.aggregateConditions(queryConditions);

    return this.http.get<Transaction[]>(this.url + '?query=' + condition).pipe(
      tap(_ => console.log(`fetched transactions for query: ${condition}`)),
      catchError(this.handleError('queryTransactions', []))
    );
  }  

  /**
   * Handle Http operation that failed.
   * Let the app continue.
   * @param operation - name of the operation that failed
   * @param result - optional value to return as the observable result
   */
  private handleError<T>(operation = 'operation', result?: T) {
    return (error: any): Observable<T> => {

      // TODO: send the error to remote logging infrastructure
      console.error(error); // log to console instead

      // TODO: better job of transforming error for user consumption
      console.log(`${operation} failed: ${error.message}`);

      // Let the app keep running by returning an empty result.
      return of(result as T);
    };
  }
}
