import { isDevMode } from '@angular/core';

/**
 * Endereço da API.
 * - Desenvolvimento (ng serve): a API roda separada em http://localhost:5228 (por isso a API libera CORS para localhost:4200).
 * - Produção (ng build): front e API ficam no mesmo domínio e o Caddy repassa /api para a API, então não há CORS.
 */
export const API_URL = isDevMode() ? 'http://localhost:5228' : '/api';
