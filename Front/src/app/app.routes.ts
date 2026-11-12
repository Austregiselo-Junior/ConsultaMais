import { Routes } from '@angular/router';
import { authGuard } from './guards/auth.guard';
import { AtualizarSenhaPage } from './pages/atualizar-senha/atualizar-senha';
import { CadastroPage } from './pages/cadastro/cadastro';
import { FinanceiroPage } from './pages/financeiro/financeiro';
import { LoginPage } from './pages/login/login';
import { PacientePage } from './pages/paciente/paciente';
import { RecuperarSenhaPage } from './pages/recuperar-senha/recuperar-senha';

export const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },
  { path: 'login', component: LoginPage },
  { path: 'cadastro', component: CadastroPage },
  { path: 'recuperar-senha', component: RecuperarSenhaPage },
  { path: 'atualizar-senha', component: AtualizarSenhaPage },
  { path: 'paciente', component: PacientePage, canActivate: [authGuard] },
  { path: 'financeiro', component: FinanceiroPage, canActivate: [authGuard] },
  { path: '**', redirectTo: 'login' },
];
