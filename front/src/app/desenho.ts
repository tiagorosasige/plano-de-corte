import { Component, input } from '@angular/core';
import { Trabalho } from './corte';

/**
 * Desenho ilustrativo da peça, sem escala. Os pontos laranja marcam soldas.
 * Cada traço leva o nome da parte, para acender a que estiver em destaque.
 */
@Component({
  selector: 'app-desenho',
  template: `
    <svg
      viewBox="0 0 320 200"
      role="img"
      [class.apagado]="destaque()"
      [attr.aria-label]="'Desenho: ' + tipo() + (destaque() ? ', destaque em ' + destaque() : '')"
    >
      @for (parte of partes[tipo()]; track parte.nome) {
        <path
          [class]="parte.classe"
          [class.destaque]="parte.nome === destaque()"
          [attr.d]="parte.d"
        />
      }
      @if (!destaque()) {
        <path class="solda" [attr.d]="soldas[tipo()]" />
      }
    </svg>
  `,
  styles: `
    svg {
      display: block;
      width: 100%;
      height: auto;
      fill: none;
      stroke-linecap: round;
    }
    .quadro {
      stroke: var(--grafite);
      stroke-width: 7;
    }
    .barra {
      stroke: var(--aco);
      stroke-width: 4;
    }
    .solda {
      stroke: var(--solda);
      stroke-width: 11;
    }
    .apagado path {
      stroke: var(--aco-claro);
    }
    .apagado path.destaque {
      stroke: var(--solda);
    }
  `,
})
export class Desenho {
  readonly tipo = input.required<Trabalho['tipo']>();
  readonly destaque = input<string>();

  protected readonly partes = {
    portao: [
      { nome: 'Travessa do quadro', classe: 'quadro', d: 'M30 30H290M30 105H290M30 180H290' },
      { nome: 'Montante do quadro', classe: 'quadro', d: 'M30 30V180M290 30V180' },
      {
        nome: 'Barra vertical',
        classe: 'barra',
        d: 'M52 30V180M74 30V180M96 30V180M118 30V180M140 30V180M162 30V180M184 30V180M206 30V180M228 30V180M250 30V180M270 30V180',
      },
    ],
    grade: [
      { nome: 'Travessa', classe: 'quadro', d: 'M40 25H280M40 100H280M40 175H280' },
      { nome: 'Lateral', classe: 'quadro', d: 'M40 25V175M280 25V175' },
      {
        nome: 'Barra vertical',
        classe: 'barra',
        d: 'M60 25V175M80 25V175M100 25V175M120 25V175M140 25V175M160 25V175M180 25V175M200 25V175M220 25V175M240 25V175M260 25V175',
      },
    ],
    escada: [
      { nome: 'Viga lateral', classe: 'quadro', d: 'M30 190L240 35M90 190L300 35' },
      {
        nome: 'Frente e fundo do degrau',
        classe: 'barra',
        d: 'M52 174h58M64 165h58M94 143h58M106 134h58M136 112h58M148 103h58M178 81h58M190 72h58M220 50h58M232 41h58',
      },
      {
        nome: 'Lado do degrau',
        classe: 'barra',
        d: 'M52 174l12-9M110 174l12-9M94 143l12-9M152 143l12-9M136 112l12-9M194 112l12-9M178 81l12-9M236 81l12-9M220 50l12-9M278 50l12-9',
      },
    ],
    corrimao: [
      { nome: 'Corrimão', classe: 'quadro', d: 'M30 106L290 36M30 120L290 50' },
      { nome: 'Montante', classe: 'quadro', d: 'M45 106V180M122 85V159M198 65V139M275 44V118' },
      { nome: 'Travessa intermediária', classe: 'barra', d: 'M45 145L275 83M45 163L275 101' },
    ],
  };

  protected readonly soldas = {
    portao: 'M30 30h0M290 30h0M30 105h0M290 105h0M30 180h0M290 180h0',
    grade: 'M40 25h0M280 25h0M40 100h0M280 100h0M40 175h0M280 175h0',
    escada: 'M52 174h0M94 143h0M136 112h0M178 81h0M220 50h0',
    corrimao: 'M45 106h0M122 85h0M198 65h0M275 44h0',
  };
}
