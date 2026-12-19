import { Component, computed, signal } from '@angular/core';
import { Trabalho, codigoDoFormulario, lerPagina } from './corte';
import { barrasDoPlano, paraGuardar, posicao } from './roteiro';

/** Onde a contagem fica guardada no aparelho, caso a tela apague ou recarregue. */
const chave = (id: string) => `oficina-${id}`;

/** Modo oficina: o celular ao lado da serra. */
@Component({
  host: { '(window:hashchange)': 'abrirDoEndereco()' },
  selector: 'app-oficina',
  styleUrl: './bancada.css',
  templateUrl: './bancada.html',
})
export class Bancada {
  private readonly tela = lerPagina<{ trabalhos: Trabalho[] }>('trabalhos');
  protected readonly aviso = signal('');
  private enviando = false;
  protected readonly codigo = codigoDoFormulario();

  protected readonly pendentes = (this.tela?.trabalhos ?? []).filter((t) => !t.cortado);

  private readonly endereco = signal(location.hash);
  protected readonly trabalho = computed(() =>
    this.pendentes.find((t) => `#${t.id}` === this.endereco()),
  );
  protected readonly barras = computed(() => {
    const trabalho = this.trabalho();
    return trabalho ? barrasDoPlano(trabalho) : [];
  });
  protected readonly total = computed(() =>
    this.barras().reduce((s, b) => s + b.pedacos.length, 0),
  );

  protected readonly feitos = signal(0);
  protected readonly mudou = signal(false);

  protected readonly atual = computed(() => {
    const onde = posicao(this.barras(), this.feitos());
    if (!onde) return null;
    const barra = this.barras()[onde.barra];
    return {
      ...onde,
      ...barra,
      proximo: barra.pedacos[onde.pedaco],
      anterior: onde.pedaco === 0 ? this.barras()[onde.barra - 1] : undefined,
    };
  });

  protected readonly guardar = computed(() =>
    paraGuardar(this.barras(), this.trabalho()?.minimoMm ?? 0),
  );

  constructor() {
    // Trabalho já guardado não precisa mais de contagem.
    for (const t of this.tela?.trabalhos ?? []) {
      if (t.cortado) localStorage.removeItem(chave(t.id));
    }
    this.retomar();
  }

  protected abrirDoEndereco(): void {
    this.endereco.set(location.hash);
    this.retomar();
    window.scrollTo(0, 0);
  }

  /** No primeiro corte o servidor trava o plano; sem a confirmação, não conta. */
  protected async cortei(): Promise<void> {
    const trabalho = this.trabalho();
    if (!trabalho || this.enviando) return;
    this.aviso.set('');
    if (this.feitos() === 0) {
      this.enviando = true;
      const resposta = await fetch(
        `/Oficina/Iniciar/${trabalho.id}?planoId=${encodeURIComponent(trabalho.planoId)}`,
        { method: 'POST', headers: { RequestVerificationToken: this.codigo } },
      ).catch(() => null);
      this.enviando = false;
      if (!resposta?.ok) {
        this.aviso.set(
          resposta?.status === 409
            ? 'O plano mudou ou já foi cortado. Recarregue a página antes de cortar.'
            : 'Sem contato com o servidor. Confira a rede e toque de novo.',
        );
        return;
      }
    }
    this.contar(Math.min(this.feitos() + 1, this.total()));
  }

  protected desfazer(): void {
    this.contar(Math.max(this.feitos() - 1, 0));
  }

  protected mm(valor: number): string {
    return valor.toLocaleString('pt-BR');
  }

  private assinatura(): string {
    return JSON.stringify(
      this.barras().map((b) => [b.perfil, b.barraMm, b.pedacos.map((p) => p.comprimentoMm)]),
    );
  }

  private contar(feitos: number): void {
    this.feitos.set(feitos);
    const trabalho = this.trabalho();
    if (trabalho) {
      localStorage.setItem(
        chave(trabalho.id),
        JSON.stringify({ feitos, assinatura: this.assinatura() }),
      );
    }
  }

  /** Volta de onde parou, desde que o plano continue o mesmo. */
  private retomar(): void {
    const trabalho = this.trabalho();
    const salvo = trabalho && JSON.parse(localStorage.getItem(chave(trabalho.id)) ?? 'null');
    const vale = salvo?.assinatura === this.assinatura();
    this.feitos.set(vale ? salvo.feitos : 0);
    this.mudou.set(!!salvo && !vale);
  }
}
