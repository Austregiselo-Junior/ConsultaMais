const FORMATO_BR = /^(\d{1,3}(\.\d{3})+|\d+)(,\d{1,2})?$/;

/** Converte um valor no formato brasileiro (1.500,00) em número; retorna null se for inválido. */
export const converterValor = (texto: string): number | null => {
  const valor = texto.trim();
  if (!FORMATO_BR.test(valor)) return null;
  return Number(valor.replace(/\./g, '').replace(',', '.'));
};
