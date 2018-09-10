import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';

import { environment } from '../../../environments/environment';
import { Observable, of } from 'rxjs';
import { catchError, map, tap, flatMap } from 'rxjs/operators';

@Injectable({
  providedIn: 'root'
})
export class AuthService {

  private _token: string;
  private _expiryDate: number;
  private _userId: string;

  public static readonly url = '/.auth/me';
  public static readonly refreshUrl = '/.auth/refresh';

  constructor(private http: HttpClient) { }

  get authHeaderName() { return "Authorization"; }

  get userId() { return this._userId; }

  private getToken(): Observable<string> {
    console.log("Getting token");

    return this.http.get<any>(AuthService.url).pipe(
      tap(res => {
        console.log('read :' + res);
      }),
      tap(res => {
        this._token = "Bearer " + res[0].access_token;
        this._expiryDate = Date.parse(res[0].expires_on);
        this._userId = res[0].user_id;
      }),
      map(_ => this._token)   // return result
    );
  }

  getBearerToken(): Observable<string> {
    console.log("Getting bearer token")

    if (!environment.production) {
      this._userId = "DEVELOPMENT";
      return of("Bearer DEVELOPMENT");
    }

    if (!this._token) {
      return this.getToken();
    }
    else if (this._expiryDate < Date.now()) {
      console.log("Expiry date: " + this._expiryDate + " is < " + Date.now());
      // refresh then get the token
      return this.http.get<any>(AuthService.refreshUrl).pipe(flatMap(_ => this.getToken()));
    }
    else {
      return of(this._token);
    }
  }
}