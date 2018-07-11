import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';

import { Observable, of } from 'rxjs';
import { catchError, map, tap } from 'rxjs/operators';

import { Category } from '../models/category';
import { environment } from '../../../environments/environment';

const httpOptions = {
  headers: new HttpHeaders({ 'Content-Type': 'application/json' })
};

@Injectable({
  providedIn: 'root'
})
export class CategoryService {

  private url = environment.serviceEndpoint + '/api/category';

  private _cachedCategories: Category[];

  constructor(private http: HttpClient) { }

  getCategories(): Observable<Category[]> {
    if (!this._cachedCategories) {
      console.log('Getting categories');
      return this.http.get<Category[]>(this.url).pipe(
        tap(c => {
          console.log('Fetched categories');
          this._cachedCategories = c;
        }),
        catchError(this.handleError('getCategories', []))
      );
    }
    else {
      return of(this._cachedCategories);
    }
  }

  createCategory(category: Category): Observable<any> {
    console.log(`Posting category: ${category.name}`);
    return this.http.post(this.url, category, httpOptions).pipe(
      tap(_ => {
        console.log(`posted category: ${category.name}`);
        this._cachedCategories.push(category);
      }),
      catchError(this.handleError<Category>('addCategory'))
    );
  }

  updateCategory(category: Category, originalName: string): Observable<any> {
    console.log(`Putting category: ${category.name}`);
    return this.http.put(this.url + '/' + encodeURI(originalName), category, httpOptions).pipe(
      tap(_ => {
        console.log(`put category: ${category.name}`);
        let i = this._cachedCategories.findIndex(c => c.name === originalName);
        if (i >= 0) this._cachedCategories[i] = category;
        else this._cachedCategories = null; // wipe the cache, we're corrupt or something
      }),
      catchError(this.handleError<Category>('updateCategory'))
    );
  }

  deleteCategory(category: Category): Observable<any> {
    console.log(`Deleting category: ${category.name}`);
    return this.http.delete(this.url + '/' + encodeURI(category.name), httpOptions).pipe(
      tap(_ => {
        console.log(`deleted category: ${category.name}`);
        let i = this._cachedCategories.findIndex(c => c.name === category.name);
        if (i >= 0) this._cachedCategories.splice(i, 1);
        else this._cachedCategories = null; // wipe the cache, we're corrupt or something
      }),
      catchError(this.handleError<Category>('deleteCategory'))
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
