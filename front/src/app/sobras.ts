import { Component } from '@angular/core';
import { codigoDoFormulario, lerPagina } from './corte';

interface Tela {
  minimoMm: number;
  barraMm: number;
  perfis: {
    perfil: string;
    pontas: {
      id: string;
      comprimentoMm: number;
      origem: string;
      guardadaEm: string;
      reservadaPara: string | null;
    }[];
  }[];
}

/** A prateleira: cada ponta guardada, em escala com a barra inteira. */
@Component({
  selector: 'app-sobras',
  template: `
    <h1>Prateleira de sobras</h1>

    <form method="post" action="/Sobras/Minimo">
      <input type="hidden" name="__RequestVerificationToken" [value]="codigo" />
      <label>
        Guardar pontas a partir de (mm)
        <input
          type="number"
          name="minimoMm"
          min="50"
          [max]="tela.barraMm"
          required
          [value]="tela.minimoMm"
        />
      </label>
      <button type="submit">Salvar</button>
    </form>

    @for (p of tela.perfis; track p.perfil) {
      <section>
        <h2>
          {{ p.perfil }} <small>{{ p.pontas.length }} {{ p.pontas.length === 1 ? 'ponta' : 'pontas' }}</small>
        </h2>
        @for (ponta of p.pontas; track ponta.id) {
          <div class="ponta">
            <strong>{{ mm(ponta.comprimentoMm) }} <small>mm</small></strong>
            <svg width="100%" height="28" role="img" [attr.aria-label]="ponta.comprimentoMm + ' mm'">
              <rect class="trilho" width="100%" height="28" />
              <rect class="aco" [attr.width]="(ponta.comprimentoMm / tela.barraMm) * 100 + '%'" height="28" />
            </svg>
            <span>
              de {{ ponta.origem }} · {{ ponta.guardadaEm }}
              @if (ponta.reservadaPara) {
                <b>Reservada: {{ ponta.reservadaPara }}</b>
              }
            </span>
          </div>
        }
      </section>
    } @empty {
      <p>A prateleira está vazia. As pontas entram quando um trabalho é marcado como cortado.</p>
    }
  `,
  styles: `
    :host {
      display: block;
    }
    h1 {
      font-size: 2.25rem;
      font-weight: 800;
    }
    h2 {
      margin-top: 2rem;
      font-size: 1.5rem;
      font-weight: 600;
    }
    h2 small,
    label,
    span {
      color: var(--aco);
    }
    label {
      font-weight: 600;
    }
    input {
      display: block;
      width: 10rem;
      font-size: 2rem;
      font-weight: 800;
    }
    form {
      display: flex;
      align-items: end;
      gap: 0.75rem;
    }
    button {
      margin-bottom: 0.5rem;
      background: var(--grafite);
      border: 0;
      border-radius: 6px;
      padding: 0.75rem 1.25rem;
      color: #fff;
      font-weight: 600;
    }
    .ponta {
      display: grid;
      grid-template-columns: 9rem minmax(0, 1fr) minmax(0, 14rem);
      align-items: center;
      gap: 1rem;
      margin-bottom: 0.5rem;
    }
    strong {
      font-size: 2rem;
      font-weight: 800;
    }
    strong small {
      font-size: 1rem;
    }
    svg {
      display: block;
    }
    .trilho {
      fill: #fff;
    }
    .aco {
      fill: var(--aco);
      stroke: var(--grafite);
      stroke-width: 2;
    }
  `,
})
export class Sobras {
  protected readonly codigo = codigoDoFormulario();
  protected readonly tela = lerPagina<Tela>('sobras') ?? { minimoMm: 500, barraMm: 6000, perfis: [] };

  protected mm(valor: number): string {
    return valor.toLocaleString('pt-BR');
  }
}
