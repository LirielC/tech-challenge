import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_BASE } from '../nucleo/api';
import {
  Beneficiario,
  BeneficiarioAtualizarRequest,
  BeneficiarioCriarRequest,
  EnvelopePaginado,
  FiltrosBeneficiario
} from './beneficiario';

@Injectable({ providedIn: 'root' })
export class BeneficiarioServico {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE);

  listar(filtros: FiltrosBeneficiario): Observable<EnvelopePaginado<Beneficiario>> {
    let params = new HttpParams();

    if (filtros.pagina) {
      params = params.set('pagina', filtros.pagina.toString());
    }

    if (filtros.tamanho) {
      params = params.set('tamanho', filtros.tamanho.toString());
    }

    if (filtros.status) {
      params = params.set('status', filtros.status);
    }

    if (filtros.plano_id) {
      params = params.set('plano_id', filtros.plano_id);
    }

    return this.http.get<EnvelopePaginado<Beneficiario>>(`${this.base}/beneficiarios`, { params });
  }

  obter(id: string): Observable<Beneficiario> {
    return this.http.get<Beneficiario>(`${this.base}/beneficiarios/${id}`);
  }

  criar(dados: BeneficiarioCriarRequest): Observable<Beneficiario> {
    return this.http.post<Beneficiario>(`${this.base}/beneficiarios`, dados);
  }

  atualizar(id: string, dados: BeneficiarioAtualizarRequest): Observable<Beneficiario> {
    return this.http.put<Beneficiario>(`${this.base}/beneficiarios/${id}`, dados);
  }

  excluir(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/beneficiarios/${id}`);
  }
}
