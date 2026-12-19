import { Component, computed, input } from '@angular/core';
import { Trabalho } from './corte';
import { Desenho } from './desenho';
import { barrasDoPlano } from './roteiro';

/** Folha A4 para a bancada: desenho, barras com as medidas e um quadrado por corte. */
@Component({
  imports: [Desenho],
  selector: 'app-folha',
  styleUrl: './folha.css',
  templateUrl: './folha.html',
})
export class Folha {
  readonly trabalho = input.required<Trabalho>();

  /** Barras numeradas na mesma ordem do modo oficina, reunidas quando são iguais. */
  protected readonly perfis = computed(() => {
    const barras = barrasDoPlano(this.trabalho());
    let numero = 0;
    return this.trabalho().perfis.map((perfil) => {
      const pecas = new Map<string, { nome: string; mm: number; quantas: number }>();
      const grupos = perfil.grupos.map((grupo) => {
        for (const p of grupo.pedacos) {
          const chave = `${p.nome}|${p.comprimentoMm}`;
          const peca = pecas.get(chave) ?? { nome: p.nome, mm: p.comprimentoMm, quantas: 0 };
          peca.quantas += grupo.vezes;
          pecas.set(chave, peca);
        }
        return { ...grupo, numeros: Array.from({ length: grupo.vezes }, () => ++numero) };
      });
      return { nome: perfil.perfil, grupos, pecas: [...pecas.values()] };
    });
  });

  protected escala(mm: number): string {
    return (mm / this.trabalho().barraMm) * 100 + '%';
  }

  protected mm(valor: number): string {
    return valor.toLocaleString('pt-BR');
  }

  protected imprimir(): void {
    window.print();
  }
}
