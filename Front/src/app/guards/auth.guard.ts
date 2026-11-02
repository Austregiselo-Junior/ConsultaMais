import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { AuthService } from '../services/auth.service';

/** Só deixa entrar nas páginas internas com uma sessão válida; senão, manda para o login. */
export const authGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  return authService.estaLogado ? true : inject(Router).createUrlTree(['/login']);
};
