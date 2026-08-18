export type StatusBeneficiario = 'ATIVO' | 'INATIVO';

export interface Beneficiario {
  id: string;
  nome_completo: string;
  cpf: string;
  data_nascimento: string;
  status: StatusBeneficiario;
  plano_id: string;
  data_cadastro: string;
}

export interface BeneficiarioCriarRequest {
  nome_completo: string;
  cpf: string;
  data_nascimento: string;
  plano_id: string;
}

export interface BeneficiarioAtualizarRequest {
  nome_completo: string;
  data_nascimento: string;
  plano_id: string;
  status: StatusBeneficiario;
}

export interface EnvelopePaginado<T> {
  dados: T[];
  pagina: number;
  tamanho: number;
  total: number;
}

export interface FiltrosBeneficiario {
  pagina?: number;
  tamanho?: number;
  status?: string;
  plano_id?: string;
}
