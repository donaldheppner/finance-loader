import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { saveAs } from 'file-saver/FileSaver';
import { Observable, of } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { environment } from '../../../environments/environment';



@Injectable({
  providedIn: 'root'
})
export class FileService {

  constructor(private http: HttpClient) { }


  // for some reason the TS definition of responseType is limited to 'json', hence "as 'json'"
  downloadFile(path: string, filename: string, headers: HttpHeaders = null): Observable<any> {
    return this.http.get<Blob>(`${environment.serviceEndpoint}/${path}`, { headers: headers, responseType: 'blob' as 'json' }).pipe(
      map(res => this.saveFile(res, filename)),
      catchError(this.handleError('downloadFile', [])));
  }

  saveFile(blobContent: Blob, fileName: string) {
    const blob = new Blob([blobContent], { type: 'application/json' });
    saveAs(blob, fileName);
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