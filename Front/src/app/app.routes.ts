import { Routes } from '@angular/router';
import { authGuard } from './guards/auth.guard';
import { AtualizarSenhaPage } from './pages/atualizar-senha/atualizar-senha';
import { CadastroPage } from './pages/cadastro/cadastro';
import { ConfirmarPage } from './pages/confirmar/confirmar';
import { LoginPage } from './pages/login/login';
import { PacientePage } from './pages/paciente/paciente';
import { RecuperarSenhaPage } from './pages/recuperar-senha/recuperar-senha';

export const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },
  { path: 'login', component: LoginPage },
  { path: 'cadastro', component: CadastroPage },
  { path: 'recuperar-senha', component: RecuperarSenhaPage },
  { path: 'atualizar-senha', component: AtualizarSenhaPage },
  // Pública: link de confirmação enviado no lembrete de WhatsApp
  { path: 'confirmar', component: ConfirmarPage },
  { path: 'paciente', component: PacientePage, canActivate: [authGuard] },
  { path: '**', redirectTo: 'login' },
];
