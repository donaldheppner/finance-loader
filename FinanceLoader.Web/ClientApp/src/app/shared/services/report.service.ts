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

  getReports(): Observable<Report[]> {
    console.log('Getting reports');
    return this.http.get<Report[]>(this.url, httpOptions).pipe(
      tap(_ => console.log('fetched reports')),
      catchError(this.handleError('getReports', []))
    );
  }

  getReport(reportId: string): Observable<ReportTransaction[]> {
    console.log(`Getting report: ${reportId}`);
    return this.http.get<ReportTransaction[]>(this.url + '/' + encodeURI(reportId), httpOptions).pipe(
      tap(_ => console.log(`fetched report: ${reportId}`)),
      catchError(this.handleError('getReports', []))
    );
  }

  downloadReport(reportId: string): Observable<any> {
    console.log(`Downloading report: ${reportId}`);
    return this.fileService.downloadFile(this.reportPath + '/' + encodeURI(reportId) + '/csv', 'report.csv', new HttpHeaders({ 'Accept': 'text/csv' }));
  }

  getReportConflicts(reportId: string): Observable<RuleConflict[]> {
    console.log(`Getting report conflicts for: ${reportId}`);
    return this.http.get<RuleConflictReport>(this.url + '/' + encodeURI(reportId) + '/conflict', httpOptions)
      .pipe(map(r => this.buildReportTransaction(r)));
  }

  generateReport(): Observable<Report> {
    console.log(`Generating a new report`);
    return this.http.post<Report>(this.url, httpOptions).pipe(
      tap(_ => console.log('Generated report')),
      catchError(this.handleError<Report>('generateReport'))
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
