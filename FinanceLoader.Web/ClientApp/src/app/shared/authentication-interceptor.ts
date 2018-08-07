import { Injectable } from '@angular/core';
import { HttpEvent, HttpInterceptor, HttpHandler, HttpRequest } from '@angular/common/http';
import { Observable } from 'rxjs';
import { flatMap } from 'rxjs/operators';
import { AuthService } from './services/auth.service';

@Injectable({
    providedIn: 'root'
})
export class AuthenticationInterceptor implements HttpInterceptor {

    public constructor(private auth: AuthService) { }

    private assignAuthHeader(req: HttpRequest<any>, token: string): HttpRequest<any> {
        if (!req.headers[this.auth.authHeaderName]) {
            console.log('Assigning authorization header');
            return req.clone({ setHeaders: { Authorization: token } })
        }
        else {
            console.log('Authorization header already present');
            return req;
        }
    }

    intercept(req: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
        if (req.url === AuthService.url) {
            console.log('Not intercepting ' + req.url);
            return next.handle(req);
        }

        if (req.url === AuthService.refreshUrl) {
            console.log('Not intercepting ' + req.url);
            return next.handle(req);
        }

        console.log('Intercepting: ' + req.url);

        return this.auth.getBearerToken().pipe(
            flatMap(token => next.handle(this.assignAuthHeader(req, token))));
    }
}
