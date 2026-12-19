import { Component, computed, input, signal } from '@angular/core';
import { codigoDoFormulario, reais } from './corte';
import type { Peca, Tipo } from './gerar';

interface Cliente {
  id: string;
  nome: string;
}

interface Produto extends Cliente {
  preco: number;
  unidade: string;
}

/** Nome, cliente e preço das barras, buscados no cadastro do ERP, e o botão de salvar. */
@Component({
  selector: 'app-salvar',
  template: `
    <h2>Salvar o trabalho</h2>

    <label>
      Nome do trabalho
      <input maxlength="100" [value]="nome()" (input)="nome.set(valor($event))" />
    </label>

    <label>
      Cliente
      <input
        placeholder="Digite para procurar no cadastro"
        [value]="cliente()?.nome ?? busca()"
        (input)="procurarCliente(valor($event))"
      />
    </label>
    @for (c of clientes(); track c.id) {
      <button type="button" class="opcao" (click)="escolherCliente(c)">{{ c.nome }}</button>
    }

    <h3>Barra de cada perfil no cadastro</h3>
    @for (perfil of perfis(); track perfil) {
      <div class="perfil">
        <strong>{{ perfil }}</strong>
        @if (escolhidos()[perfil]; as p) {
          <span>{{ p.nome }} · {{ reais(p.preco) }} por {{ p.unidade || 'unidade' }}</span>
        } @else {
          <span>Sem escolha: vale o produto de mesmo nome, se houver.</span>
        }
        <input
          [attr.aria-label]="'Procurar produto para ' + perfil"
          placeholder="Procurar produto"
          (input)="procurarProduto(perfil, valor($event))"
        />
        @if (procurando() === perfil) {
          @for (p of produtos(); track p.id) {
            <button type="button" class="opcao" (click)="escolherProduto(perfil, p)">
              {{ p.nome }} · {{ reais(p.preco) }} por {{ p.unidade || 'unidade' }}
            </button>
          }
        }
      </div>
    }

    @if (erro()) {
      <p class="erro" role="alert">{{ erro() }}</p>
    }
    <button type="button" class="salvar" [disabled]="salvando()" (click)="salvar()">
      Salvar e ver o plano de corte
    </button>
  `,
  styles: `
    :host {
      display: block;
    }
    h2 {
      font-size: 1.35rem;
      font-weight: 600;
    }
    h3 {
      margin-top: 1rem;
      font-size: 1.1rem;
      font-weight: 600;
    }
    label {
      display: block;
      color: var(--aco);
      font-weight: 600;
    }
    input {
      display: block;
      width: 100%;
      border: 1px solid var(--aco-claro);
      border-radius: 4px;
      padding: 0.4rem 0.6rem;
      color: var(--grafite);
    }
    .perfil {
      border-top: 1px solid var(--aco-claro);
      padding: 0.5rem 0;
    }
    .perfil span {
      display: block;
      color: var(--aco);
    }
    button {
      display: block;
      width: 100%;
      border: 1px solid var(--aco-claro);
      border-radius: 6px;
      padding: 0.4rem 0.75rem;
      background: #fff;
      color: var(--grafite);
      text-align: left;
    }
    .salvar {
      margin-top: 1rem;
      background: var(--grafite);
      color: #fff;
      padding: 0.9rem;
      font-size: 1.2rem;
      font-weight: 800;
      text-align: center;
    }
    .erro {
      color: #b42318;
      font-weight: 600;
    }
  `,
})
export class Salvar {
  readonly tipo = input.required<Tipo>();
  readonly medida = input.required<string>();
  readonly pecas = input.required<Peca[]>();

  protected readonly reais = reais;
  protected readonly nome = signal('');
  protected readonly busca = signal('');
  protected readonly cliente = signal<Cliente | null>(null);
  protected readonly clientes = signal<Cliente[]>([]);
  protected readonly procurando = signal('');
  protected readonly produtos = signal<Produto[]>([]);
  protected readonly escolhidos = signal<Record<string, Produto>>({});
  protected readonly erro = signal('');
  protected readonly salvando = signal(false);

  protected readonly perfis = computed(() => [
    ...new Set(
      this.pecas()
        .filter((p) => p.quantidade > 0)
        .map((p) => p.perfil),
    ),
  ]);

  protected valor(evento: Event): string {
    return (evento.target as HTMLInputElement).value;
  }

  protected async procurarCliente(texto: string): Promise<void> {
    this.cliente.set(null);
    this.busca.set(texto);
    const achados = await this.buscar<Cliente>('Clientes', texto);
    // Resposta atrasada de uma digitação antiga é descartada.
    if (this.busca() === texto && !this.cliente()) this.clientes.set(achados);
  }

  protected escolherCliente(cliente: Cliente): void {
    this.cliente.set(cliente);
    this.clientes.set([]);
  }

  protected async procurarProduto(perfil: string, texto: string): Promise<void> {
    this.procurando.set(perfil);
    this.produtos.set(await this.buscar<Produto>('Produtos', texto));
  }

  protected escolherProduto(perfil: string, produto: Produto): void {
    this.escolhidos.update((todos) => ({ ...todos, [perfil]: produto }));
    this.procurando.set('');
  }

  private async buscar<T>(onde: string, texto: string): Promise<T[]> {
    if (texto.trim().length < 2) return [];
    const resposta = await fetch(`/Trabalho/${onde}?q=${encodeURIComponent(texto.trim())}`).catch(
      () => null,
    );
    return resposta?.ok ? resposta.json() : [];
  }

  protected async salvar(): Promise<void> {
    this.erro.set('');
    this.salvando.set(true);
    const produtos = Object.fromEntries(
      Object.entries(this.escolhidos()).map(([perfil, p]) => [perfil, p.id]),
    );
    const resposta = await fetch('/Trabalho/Salvar', {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        RequestVerificationToken: codigoDoFormulario(),
      },
      body: JSON.stringify({
        nome: this.nome(),
        clienteId: this.cliente()?.id ?? '',
        tipo: this.tipo(),
        medida: this.medida(),
        pecas: this.pecas(),
        produtos,
      }),
    }).catch(() => null);
    const corpo = await resposta?.json().catch(() => null);
    if (resposta?.ok && corpo?.id) {
      location.href = `/#${corpo.id}`;
      return;
    }
    this.erro.set(corpo?.erro ?? 'Não foi possível salvar. Tente de novo.');
    this.salvando.set(false);
  }
}
