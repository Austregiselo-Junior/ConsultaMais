import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';

import { AuthService } from '../services/auth.service';

/**
 * Envia o token JWT em todas as requisições (Authorization: Bearer ...).
 * Se a API responder 401 (token expirado ou sessão encerrada), limpa a sessão e volta ao login.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  const token = authService.token;
  const requisicao = token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;

  return next(requisicao).pipe(
    catchError((err: HttpErrorResponse) => {
      // No login, 401 significa CPF/senha inválidos: a própria tela trata a mensagem
      if (err.status === 401 && !req.url.endsWith('/Auth/login')) {
        authService.limparSessao();
        router.navigate(['/login']);
      }
      return throwError(() => err);
    }),
  );
};
