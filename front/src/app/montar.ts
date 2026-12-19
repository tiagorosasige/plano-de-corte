import { Component, computed, signal } from '@angular/core';
import { MODELOS, Medidas, Peca, Tipo, desenhar, gerarPecas } from './gerar';
import { Salvar } from './salvar';

const BARRA_MM = 6000;

interface Linha extends Peca {
  chave: string;
  manual: boolean;
  alterada: boolean;
}

/** O que a pessoa digitou para um tipo. Trocar de tipo não apaga os outros. */
interface Rascunho {
  medidas: Record<keyof Medidas, string>;
  ajustes: Record<string, Partial<Peca>>;
  extras: (Peca & { chave: string })[];
}

function novoRascunho(tipo: Tipo): Rascunho {
  const { largura, altura, espaco } = MODELOS[tipo].inicial;
  return {
    medidas: { largura: String(largura), altura: String(altura), espaco: String(espaco) },
    ajustes: {},
    extras: [],
  };
}

@Component({
  imports: [Salvar],
  selector: 'app-montar',
  styleUrl: './montar.css',
  templateUrl: './montar.html',
})
export class Montar {
  protected readonly tipos = Object.keys(MODELOS) as Tipo[];
  protected readonly modelos = MODELOS;
  protected readonly campos: (keyof Medidas)[] = ['largura', 'altura', 'espaco'];
  protected readonly barraMm = BARRA_MM;

  protected readonly tipo = signal<Tipo>('portao');
  private readonly rascunhos = signal<Record<Tipo, Rascunho>>({
    portao: novoRascunho('portao'),
    grade: novoRascunho('grade'),
    escada: novoRascunho('escada'),
    corrimao: novoRascunho('corrimao'),
  });
  private proxima = 1;

  protected readonly rascunho = computed(() => this.rascunhos()[this.tipo()]);

  protected readonly erros = computed(() =>
    this.campos.flatMap((campo) => {
      const [minimo, maximo] = MODELOS[this.tipo()].limites[campo];
      const valor = Number(this.rascunho().medidas[campo] || NaN);
      return valor >= minimo && valor <= maximo
        ? []
        : [`${MODELOS[this.tipo()].rotulos[campo]}: de ${minimo} a ${maximo} mm.`];
    }),
  );

  private readonly medidas = computed<Medidas | null>(() => {
    if (this.erros().length) return null;
    const { largura, altura, espaco } = this.rascunho().medidas;
    return { largura: Number(largura), altura: Number(altura), espaco: Number(espaco) };
  });

  protected readonly desenho = computed(() => {
    const medidas = this.medidas();
    return medidas && desenhar(this.tipo(), medidas);
  });

  protected readonly linhas = computed<Linha[]>(() => {
    const medidas = this.medidas();
    const { ajustes, extras } = this.rascunho();
    const automaticas = medidas ? gerarPecas(this.tipo(), medidas) : [];
    return [
      ...automaticas.map((p) => ({
        ...p,
        ...ajustes[p.nome],
        chave: p.nome,
        manual: false,
        alterada: p.nome in ajustes,
      })),
      ...extras.map((p) => ({ ...p, manual: true, alterada: false })),
    ];
  });

  protected readonly medida = computed(() => {
    const m = this.medidas();
    return m
      ? `${m.largura.toLocaleString('pt-BR')} × ${m.altura.toLocaleString('pt-BR')} mm`
      : '';
  });

  /** As peças como vão para o servidor, sem os campos de controle da tela. */
  protected readonly pecas = computed<Peca[]>(() =>
    this.linhas().map(({ nome, perfil, comprimentoMm, quantidade }) => ({
      nome,
      perfil,
      comprimentoMm,
      quantidade,
    })),
  );

  protected readonly total = computed(() =>
    this.linhas().reduce((soma, l) => soma + l.quantidade, 0),
  );

  private mudar(mudanca: (r: Rascunho) => Partial<Rascunho>): void {
    const tipo = this.tipo();
    this.rascunhos.update((todos) => ({
      ...todos,
      [tipo]: { ...todos[tipo], ...mudanca(todos[tipo]) },
    }));
  }

  protected medir(campo: keyof Medidas, evento: Event): void {
    const valor = (evento.target as HTMLInputElement).value;
    this.mudar((r) => ({ medidas: { ...r.medidas, [campo]: valor } }));
  }

  protected editar(linha: Linha, campo: keyof Peca, evento: Event): void {
    const entrada = evento.target as HTMLInputElement;
    let valor: string | number = entrada.value.trim();
    if (campo === 'comprimentoMm' || campo === 'quantidade') {
      const numero = Number(valor);
      const minimo = campo === 'quantidade' ? 0 : 1;
      if (!valor || !Number.isInteger(numero) || numero < minimo) {
        entrada.value = String(linha[campo]);
        return;
      }
      valor = numero;
    }
    this.mudar((r) =>
      linha.manual
        ? { extras: r.extras.map((p) => (p.chave === linha.chave ? { ...p, [campo]: valor } : p)) }
        : { ajustes: { ...r.ajustes, [linha.chave]: { ...r.ajustes[linha.chave], [campo]: valor } } },
    );
  }

  protected incluir(): void {
    const chave = `manual-${this.proxima++}`;
    const perfil = this.linhas()[0]?.perfil ?? '';
    this.mudar((r) => ({
      extras: [...r.extras, { chave, nome: 'Peça nova', perfil, comprimentoMm: 500, quantidade: 1 }],
    }));
  }

  /** Peça à mão é removida; peça automática alterada volta ao calculado. */
  protected desfazer(linha: Linha): void {
    this.mudar((r) => {
      const { [linha.chave]: _, ...ajustes } = r.ajustes;
      return { ajustes, extras: r.extras.filter((p) => p.chave !== linha.chave) };
    });
  }
}
