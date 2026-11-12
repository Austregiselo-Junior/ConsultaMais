/** Aplica a máscara 000.000.000-00; valores que não têm 11 dígitos ficam como estão. */
export const formatarCpf = (cpf: string): string =>
  cpf.replace(/^(\d{3})(\d{3})(\d{3})(\d{2})$/, '$1.$2.$3-$4');
