import { Component, input, signal } from '@angular/core';
import { Trabalho, codigoDoFormulario, metros, reais } from './corte';
import { Desenho } from './desenho';

interface Escolhido {
  nome: string;
  comprimentoMm: number;
  perfil: string;
}

/** Plano de corte de um trabalho: cada barra inteira, em escala. */
@Component({
  imports: [Desenho],
  selector: 'app-plano',
  styleUrl: './plano.css',
  templateUrl: './plano.html',
})
export class Plano {
  readonly trabalho = input.required<Trabalho>();

  protected readonly codigo = codigoDoFormulario();
  protected readonly confirmando = signal(false);
  protected readonly metros = metros;
  protected readonly reais = reais;
  protected readonly escolhido = signal<Escolhido | null>(null);

  /** Posição ou largura em relação à barra inteira. */
  protected escala(mm: number): string {
    return (mm / this.trabalho().barraMm) * 100 + '%';
  }

  protected mm(valor: number): string {
    return valor.toLocaleString('pt-BR');
  }

  protected escolher(nome: string, comprimentoMm: number, perfil: string): void {
    this.escolhido.set({ nome, comprimentoMm, perfil });
  }
}
