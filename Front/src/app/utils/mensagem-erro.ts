import { HttpErrorResponse } from '@angular/common/http';

/**
 * Extrai a mensagem de erro devolvida pela API:
 * - { message } dos controllers e das procedures (SIGNAL);
 * - ProblemDetails com "errors" das validações dos DTOs (ex.: código com menos de 6 dígitos).
 */
export function mensagemDeErro(err: HttpErrorResponse): string {
  if (err.status === 0) return 'Não foi possível conectar à API.';

  const corpo = err.error;
  const primeiraValidacao = corpo?.errors ? Object.values<string[]>(corpo.errors)[0]?.[0] : undefined;

  return corpo?.message ?? primeiraValidacao ?? corpo?.detail ?? corpo?.title ?? 'Erro inesperado. Tente novamente.';
}
