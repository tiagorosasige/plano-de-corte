import { Component, computed, signal } from '@angular/core';
import { Trabalho, lerPagina, metros, reais } from './corte';
import { Desenho } from './desenho';
import { Folha } from './folha';
import { Plano } from './plano';

@Component({
  imports: [Desenho, Folha, Plano],
  host: { '(window:hashchange)': 'abrirDoEndereco()' },
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly metros = metros;
  protected readonly reais = reais;

  private readonly tela = lerPagina<{ trabalhos: Trabalho[] }>('trabalhos');

  // Mais novos primeiro, como o servidor manda.
  protected readonly trabalhos = (this.tela?.trabalhos ?? []).map((trabalho) => ({
    ...trabalho,
    percentual: Math.round((trabalho.sobraMm / trabalho.materialMm) * 100),
  }));

  /** O trabalho aberto fica no endereço (#id), e o botão voltar funciona. */
  private readonly endereco = signal(location.hash);
  protected readonly aberto = computed(() => {
    const id = this.endereco().slice(1).replace('-folha', '');
    return this.trabalhos.find((t) => t.id === id);
  });
  protected readonly naFolha = computed(() => this.endereco().endsWith('-folha'));

  protected abrirDoEndereco(): void {
    this.endereco.set(location.hash);
    window.scrollTo(0, 0);
  }
}
