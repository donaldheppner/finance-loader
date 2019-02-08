import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';

import { environment } from '../../../environments/environment';
import { Observable, of } from 'rxjs';
import { Report } from '../models/report';
import { tap, catchError, map } from 'rxjs/operators';
import { ReportTransaction } from '../models/reportTransaction';
import { Transaction } from '../models/transaction';
import { Rule } from '../models/rule';
import { RuleConflict } from '../models/ruleConflict';
import { FileService } from './file.service';
import { QueryCondition } from '../models/queryCondition';

const httpOptions = {
  headers: new HttpHeaders({ 'Content-Type': 'application/json' })
};

class RuleConflictReportItem {
  transaction: Transaction;
  ruleIds: string[];
}

class RuleConflictReport {
  conflicts: RuleConflictReportItem[];
  rules: Rule[];
}

@Injectable({
  providedIn: 'root'
})
export class ReportService {

  private reportPath = 'api/report';
  private url = environment.serviceEndpoint + '/' + this.reportPath;

  constructor(private http: HttpClient, private fileService: FileService) { }

  getReport(): Observable<ReportTransaction[]> {
    console.log('Getting report');
    return this.http.get<ReportTransaction[]>(this.url, httpOptions).pipe(
      tap(_ => console.log('Fetched report')),
      catchError(this.handleError('getReports', []))
    );
  }

  downloadReport(): Observable<any> {
    console.log('Downloading report');
    return this.fileService.downloadFile(this.reportPath + '/csv', 'report.csv', new HttpHeaders({ 'Accept': 'text/csv' }));
  }

  getReportConflicts(): Observable<RuleConflict[]> {
    console.log('Getting report conflicts for');
    return this.http.get<RuleConflictReport>(this.url + '/conflict', httpOptions)
      .pipe(map(r => this.buildReportTransaction(r)));
  }

  generateReport(): Observable<any> {
    console.log('Generating a new report');
    return this.http.post(this.url, httpOptions).pipe(
      tap(_ => console.log('Generated report')),
      catchError(this.handleError<Report>('generateReport'))
    );
  }

  queryTransactions(queryConditions: QueryCondition[]): Observable<ReportTransaction[]> {
    console.log('Getting tranasction reports for query conditions');
    var condition = QueryCondition.aggregateConditions(queryConditions);

    return this.http.get<ReportTransaction[]>(this.url + '?query=' + condition).pipe(
      tap(_ => console.log(`fetched transaction reports for query: ${condition}`)),
      catchError(this.handleError('queryTransactions', []))
    );
  }  
  
  private buildReportTransaction(report: RuleConflictReport): RuleConflict[] {
    // extract the rules into a dictionary (id, rule)
    let rules: { [id: string]: Rule } = {};
    report.rules.forEach(r => rules[r.id] = r);

    let result: RuleConflict[] = [];
    report.conflicts.forEach(c=> {
      let r: Rule[] = [];
      c.ruleIds.forEach(id=> r.push(rules[id]));
      result.push({ transaction: c.transaction, rules: r });
    });

    return result;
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
