import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import { mensagemDeErro } from '../nucleo/api';
import { Plano } from '../planos/plano';
import { PlanoServico } from '../planos/plano-servico';
import { Beneficiario } from './beneficiario';
import { BeneficiarioForm } from './beneficiario-form';
import { BeneficiarioServico } from './beneficiario-servico';

@Component({
  selector: 'app-beneficiarios-lista',
  standalone: true,
  imports: [BeneficiarioForm],
  templateUrl: './beneficiarios-lista.html',
  styleUrl: './beneficiarios-lista.css'
})
export class BeneficiariosLista {
  private readonly servicoBeneficiario = inject(BeneficiarioServico);
  private readonly servicoPlano = inject(PlanoServico);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly beneficiarios = signal<Beneficiario[]>([]);
  protected readonly planos = signal<Plano[]>([]);
  protected readonly mapaPlanos = signal<Map<string, string>>(new Map());

  protected readonly carregando = signal(true);
  protected readonly erro = signal<string | null>(null);

  // Estado da paginação e filtros
  protected readonly pagina = signal(1);
  protected readonly tamanho = signal(10);
  protected readonly total = signal(0);
  protected readonly statusFiltro = signal('');
  protected readonly planoFiltro = signal('');

  // Controle de modal
  protected readonly exibindoForm = signal(false);
  protected readonly beneficiarioEmEdicao = signal<Beneficiario | null>(null);

  constructor() {
    this.carregarPlanos();
    this.carregar();
  }

  private carregarPlanos(): void {
    this.servicoPlano
      .listar()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (lista) => {
          this.planos.set(lista);
          const mapa = new Map<string, string>();
          for (const p of lista) {
            mapa.set(p.id, p.nome);
          }
          this.mapaPlanos.set(mapa);
        },
        error: (resposta: HttpErrorResponse) => {
          this.erro.set(mensagemDeErro(resposta));
        }
      });
  }

  protected carregar(): void {
    this.carregando.set(true);
    this.erro.set(null);

    const filtros = {
      pagina: this.pagina(),
      tamanho: this.tamanho(),
      status: this.statusFiltro() || undefined,
      plano_id: this.planoFiltro() || undefined
    };

    this.servicoBeneficiario
      .listar(filtros)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (envelope) => {
          this.beneficiarios.set(envelope.dados);
          this.pagina.set(envelope.pagina);
          this.tamanho.set(envelope.tamanho);
          this.total.set(envelope.total);
          this.carregando.set(false);
        },
        error: (resposta: HttpErrorResponse) => {
          this.erro.set(mensagemDeErro(resposta));
          this.carregando.set(false);
        }
      });
  }

  protected alterarStatusFiltro(evento: Event): void {
    const valor = (evento.target as HTMLSelectElement).value;
    this.statusFiltro.set(valor);
    this.pagina.set(1);
    this.carregar();
  }

  protected alterarPlanoFiltro(evento: Event): void {
    const valor = (evento.target as HTMLSelectElement).value;
    this.planoFiltro.set(valor);
    this.pagina.set(1);
    this.carregar();
  }

  protected alterarTamanhoPagina(evento: Event): void {
    const valor = Number((evento.target as HTMLSelectElement).value);
    this.tamanho.set(valor);
    this.pagina.set(1);
    this.carregar();
  }

  protected paginaAnterior(): void {
    if (this.pagina() > 1) {
      this.pagina.update((p) => p - 1);
      this.carregar();
    }
  }

  protected proximaPagina(): void {
    if (this.pagina() * this.tamanho() < this.total()) {
      this.pagina.update((p) => p + 1);
      this.carregar();
    }
  }

  protected abrirNovo(): void {
    this.beneficiarioEmEdicao.set(null);
    this.exibindoForm.set(true);
  }

  protected editar(b: Beneficiario): void {
    this.beneficiarioEmEdicao.set(b);
    this.exibindoForm.set(true);
  }

  protected excluir(b: Beneficiario): void {
    if (!confirm(`Deseja realmente excluir o beneficiário "${b.nome_completo}"?`)) {
      return;
    }

    this.erro.set(null);

    this.servicoBeneficiario
      .excluir(b.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.carregar();
        },
        error: (resposta: HttpErrorResponse) => {
          this.erro.set(`Falha ao excluir beneficiário: ${mensagemDeErro(resposta)}`);
        }
      });
  }

  protected fecharModal(): void {
    this.exibindoForm.set(false);
    this.beneficiarioEmEdicao.set(null);
  }

  protected aoSalvar(): void {
    this.fecharModal();
    this.carregar();
  }

  protected obterNomeDoPlano(planoId: string): string {
    return this.mapaPlanos().get(planoId) || planoId;
  }

  protected totalPaginas(): number {
    return Math.ceil(this.total() / this.tamanho()) || 1;
  }
}
