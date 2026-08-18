import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import { mensagemDeErro } from '../nucleo/api';
import { Plano } from '../planos/plano';
import { PlanoServico } from '../planos/plano-servico';
import { Beneficiario, StatusBeneficiario } from './beneficiario';
import { BeneficiarioServico } from './beneficiario-servico';

function cpfValidador(control: AbstractControl): ValidationErrors | null {
  const valor = control.value ? String(control.value).trim() : '';
  if (!valor) return null;
  if (valor.length !== 11 || !/^\d+$/.test(valor)) return { cpfInvalido: true };
  if (/^(\d)\1{10}$/.test(valor)) return { cpfInvalido: true };

  const digitos = valor.split('').map(Number);
  const calc = (pesoInicial: number) => {
    let soma = 0;
    for (let i = 0; i < pesoInicial - 1; i++) {
      soma += digitos[i] * (pesoInicial - i);
    }
    const resto = (soma * 10) % 11;
    return resto === 10 ? 0 : resto;
  };

  if (calc(10) !== digitos[9] || calc(11) !== digitos[10]) {
    return { cpfInvalido: true };
  }

  return null;
}

function dataPassadaValidador(control: AbstractControl): ValidationErrors | null {
  const valor = control.value;
  if (!valor) return null;
  const data = new Date(valor + 'T00:00:00');
  const hoje = new Date();
  hoje.setHours(0, 0, 0, 0);
  if (data >= hoje) {
    return { dataFutura: true };
  }
  return null;
}

@Component({
  selector: 'app-beneficiario-form',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './beneficiario-form.html',
  styleUrl: './beneficiario-form.css'
})
export class BeneficiarioForm implements OnChanges {
  private readonly fb = inject(FormBuilder);
  private readonly servicoBeneficiario = inject(BeneficiarioServico);
  private readonly servicoPlano = inject(PlanoServico);
  private readonly destroyRef = inject(DestroyRef);

  @Input() beneficiarioParaEditar: Beneficiario | null = null;
  @Output() salvo = new EventEmitter<void>();
  @Output() cancelado = new EventEmitter<void>();

  protected readonly planos = signal<Plano[]>([]);
  protected readonly salvando = signal(false);
  protected readonly erro = signal<string | null>(null);

  protected readonly form = this.fb.group({
    nome_completo: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(120)]],
    cpf: ['', [Validators.required, cpfValidador]],
    data_nascimento: ['', [Validators.required, dataPassadaValidador]],
    plano_id: ['', [Validators.required]],
    status: ['ATIVO' as StatusBeneficiario, [Validators.required]]
  });

  constructor() {
    this.carregarPlanos();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['beneficiarioParaEditar']) {
      if (this.beneficiarioParaEditar) {
        this.form.patchValue({
          nome_completo: this.beneficiarioParaEditar.nome_completo,
          cpf: this.beneficiarioParaEditar.cpf,
          data_nascimento: this.beneficiarioParaEditar.data_nascimento,
          plano_id: this.beneficiarioParaEditar.plano_id,
          status: this.beneficiarioParaEditar.status
        });
        this.form.controls.cpf.disable();

        if (this.beneficiarioParaEditar.status === 'INATIVO') {
          this.form.controls.nome_completo.disable();
          this.form.controls.data_nascimento.disable();
          this.form.controls.plano_id.disable();
        } else {
          this.form.controls.nome_completo.enable();
          this.form.controls.data_nascimento.enable();
          this.form.controls.plano_id.enable();
        }
      } else {
        this.form.reset({
          status: 'ATIVO'
        });
        this.form.controls.cpf.enable();
        this.form.controls.nome_completo.enable();
        this.form.controls.data_nascimento.enable();
        this.form.controls.plano_id.enable();
      }
    }
  }

  protected aoMudarStatus(evento: Event): void {
    const status = (evento.target as HTMLSelectElement).value;
    if (this.beneficiarioParaEditar && this.beneficiarioParaEditar.status === 'INATIVO') {
      if (status === 'ATIVO') {
        this.form.controls.nome_completo.enable();
        this.form.controls.data_nascimento.enable();
        this.form.controls.plano_id.enable();
      } else {
        this.form.controls.nome_completo.disable();
        this.form.controls.data_nascimento.disable();
        this.form.controls.plano_id.disable();
      }
    }
  }

  private carregarPlanos(): void {
    this.servicoPlano
      .listar()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (planos) => this.planos.set(planos),
        error: (resposta: HttpErrorResponse) => this.erro.set(mensagemDeErro(resposta))
      });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.salvando.set(true);
    this.erro.set(null);

    const raw = this.form.getRawValue();

    if (this.beneficiarioParaEditar) {
      const payload = {
        nome_completo: raw.nome_completo!,
        data_nascimento: raw.data_nascimento!,
        plano_id: raw.plano_id!,
        status: raw.status as StatusBeneficiario
      };

      this.servicoBeneficiario
        .atualizar(this.beneficiarioParaEditar.id, payload)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: () => {
            this.salvando.set(false);
            this.salvo.emit();
          },
          error: (resposta: HttpErrorResponse) => {
            this.salvando.set(false);
            this.erro.set(mensagemDeErro(resposta));
          }
        });
    } else {
      const payload = {
        nome_completo: raw.nome_completo!,
        cpf: raw.cpf!,
        data_nascimento: raw.data_nascimento!,
        plano_id: raw.plano_id!
      };

      this.servicoBeneficiario
        .criar(payload)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: () => {
            this.salvando.set(false);
            this.salvo.emit();
          },
          error: (resposta: HttpErrorResponse) => {
            this.salvando.set(false);
            this.erro.set(mensagemDeErro(resposta));
          }
        });
    }
  }

  protected fechar(): void {
    this.cancelado.emit();
  }
}
