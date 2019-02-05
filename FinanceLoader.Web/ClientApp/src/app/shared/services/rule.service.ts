import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';

import { Observable, of } from 'rxjs';
import { catchError, map, tap } from 'rxjs/operators';

import { Rule } from '../models/rule';
import { environment } from '../../../environments/environment';

const httpOptions = {
  headers: new HttpHeaders({ 'Content-Type': 'application/json' })
};

@Injectable({
  providedIn: 'root'
})
export class RuleService {

  private url = environment.serviceEndpoint + '/api/rule';

  constructor(private http: HttpClient) { }

  getRules(category: string): Observable<Rule[]> {
    console.log(`Getting rules for category: ${category}`);
    return this.http.get<Rule[]>(this.url + "?category=" + encodeURI(category)).pipe(
      tap(_ => console.log('fetched rules')),
      catchError(this.handleError('getRules', []))
    );
  }

  updateRule(rule: Rule): Observable<any> {
    console.log(`Putting rule: ${rule.id}`);
    return this.http.put(this.url + '/' + rule.id, rule, httpOptions).pipe(
      tap(_ => console.log(`put rule: ${rule.id}`)),
      catchError(this.handleError<Rule>('updateRule'))
    );
  }

  createRule(rule: Rule): Observable<Rule> {
    console.log(`Posting rule for category: ${rule.category}`);
    return this.http.post<Rule>(this.url, rule, httpOptions).pipe(
      tap(_ => console.log(`Created rule: ${rule.description}`)),
      catchError(this.handleError<Rule>('createRule'))
    );
  }

  deleteRule(rule: Rule): Observable<any> {
    console.log(`Deleting rule: ${rule.id}`);
    return this.http.delete(this.url + '/' + encodeURI(rule.id), httpOptions).pipe(
      tap(_ => console.log(`deleted rule: ${rule.id}`)),
      catchError(this.handleError<Rule>('deleteRule'))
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
