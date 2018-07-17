import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';

import { environment } from '../../../environments/environment';
import { Observable, of } from 'rxjs';
import { catchError, map, tap } from 'rxjs/operators';

@Injectable({
  providedIn: 'root'
})
export class AuthService {

  private _token: string;
  public static readonly url = '/.auth/me';

  constructor(private http: HttpClient) { }

  get authHeaderName() { return "Authorization"; }

  getBearerToken(): Observable<string> {
    if (!this._token) {
      if (!environment.production) {
        this._token = "Bearer DEVELOPMENT";
        return of(this._token);
      }
      else {
        return this.http.get<any>(AuthService.url).pipe(
          tap(res => {
            console.log('read :' + res);
          }),
          tap(res => this._token = "Bearer " + res[0].access_token), // cache result
          map(_ => this._token)                                           // return result
        );
      }
    }
    else {
      return of(this._token);
    }
  }

}
