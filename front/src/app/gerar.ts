/** Regras que transformam as medidas em lista de peças e desenho. Tudo em milímetros. */

export type Tipo = 'portao' | 'grade' | 'escada' | 'corrimao';

export interface Medidas {
  largura: number;
  altura: number;
  espaco: number;
}

export interface Peca {
  nome: string;
  perfil: string;
  comprimentoMm: number;
  quantidade: number;
}

export interface Modelo {
  nome: string;
  rotulos: Record<keyof Medidas, string>;
  limites: Record<keyof Medidas, [number, number]>;
  inicial: Medidas;
}

const LADOS = { largura: 'Largura', altura: 'Altura', espaco: 'Espaço entre as barras' };
const VAOS: Modelo['limites'] = { largura: [300, 12000], altura: [300, 6000], espaco: [20, 1000] };

export const MODELOS: Record<Tipo, Modelo> = {
  portao: {
    nome: 'Portão',
    rotulos: LADOS,
    limites: VAOS,
    inicial: { largura: 3000, altura: 2100, espaco: 110 },
  },
  grade: {
    nome: 'Grade',
    rotulos: LADOS,
    limites: VAOS,
    inicial: { largura: 1500, altura: 1200, espaco: 110 },
  },
  escada: {
    nome: 'Escada',
    rotulos: { largura: 'Largura do degrau', altura: 'Altura total', espaco: 'Altura entre degraus' },
    limites: { largura: [400, 3000], altura: [300, 6000], espaco: [150, 250] },
    inicial: { largura: 900, altura: 2520, espaco: 180 },
  },
  corrimao: {
    nome: 'Corrimão',
    rotulos: { largura: 'Comprimento', altura: 'Altura', espaco: 'Espaço entre os montantes' },
    limites: { largura: [300, 12000], altura: [500, 1500], espaco: [100, 2000] },
    inicial: { largura: 4200, altura: 900, espaco: 1000 },
  },
};

const PISADA = 280;

/** Quantas barras internas são precisas para nenhum vão passar do espaço pedido. */
function distribuir(vao: number, barra: number, espaco: number) {
  const quantas = Math.max(0, Math.ceil((vao - espaco) / (barra + espaco)));
  const folga = (vao - quantas * barra) / (quantas + 1);
  return { quantas, folga };
}

function degraus({ altura, espaco }: Medidas) {
  const quantos = Math.ceil(altura / espaco);
  return { quantos, espelho: altura / quantos, avanco: quantos * PISADA };
}

function peca(nome: string, perfil: string, comprimento: number, quantidade: number): Peca {
  return { nome, perfil, comprimentoMm: Math.round(comprimento), quantidade };
}

export function gerarPecas(tipo: Tipo, m: Medidas): Peca[] {
  const { largura: L, altura: A, espaco: e } = m;
  switch (tipo) {
    case 'portao': {
      const { quantas } = distribuir(L - 100, 30, e);
      return [
        peca('Montante do quadro', 'Metalon 50×30', A, 2),
        peca('Travessa do quadro', 'Metalon 50×30', L - 100, 3),
        peca('Barra vertical', 'Metalon 30×20', A - 100, quantas),
      ];
    }
    case 'grade': {
      const { quantas } = distribuir(L - 64, 13, e);
      return [
        peca('Lateral', 'Barra chata 1.1/4"', A, 2),
        peca('Travessa', 'Barra chata 1.1/4"', L - 64, 3),
        peca('Barra vertical', 'Ferro quadrado 1/2"', A - 64, quantas),
      ];
    }
    case 'escada': {
      const { quantos, avanco } = degraus(m);
      return [
        peca('Viga lateral', 'Perfil U 100×40', Math.hypot(avanco, A), 2),
        peca('Frente e fundo do degrau', 'Cantoneira 1.1/2"', L, quantos * 2),
        peca('Lado do degrau', 'Cantoneira 1.1/2"', PISADA, quantos * 2),
      ];
    }
    case 'corrimao': {
      const { quantas } = distribuir(L - 100, 50, e);
      return [
        peca('Corrimão', 'Tubo redondo 2"', L, 1),
        peca('Montante', 'Tubo redondo 2"', A, quantas + 2),
        peca('Travessa intermediária', 'Tubo redondo 1"', L, 2),
      ];
    }
  }
}

export interface Cota {
  linha: string;
  x: number;
  y: number;
  texto: string;
  emPe?: boolean;
}

export interface Desenhado {
  caixa: string;
  quadro: string;
  barras: string;
  cotas: Cota[];
}

const mm = (v: number) => Math.round(v).toLocaleString('pt-BR');

/** Desenho em escala, ajustado para caber em 600 × 400, com as cotas em volta. */
export function desenhar(tipo: Tipo, m: Medidas): Desenhado {
  const { largura: L, altura: A, espaco: e } = m;
  const comprimento = tipo === 'escada' ? degraus(m).avanco : L;
  const s = Math.min(600 / comprimento, 400 / A);
  const w = comprimento * s;
  const h = A * s;

  const horizontal = (x1: number, x2: number, y: number, texto: string): Cota => ({
    linha: `M${x1} ${y}H${x2}M${x1} ${y - 6}v12M${x2} ${y - 6}v12`,
    x: (x1 + x2) / 2,
    y: y + 18,
    texto,
  });
  const vertical = (y1: number, y2: number, x: number, texto: string): Cota => ({
    linha: `M${x} ${y1}V${y2}M${x - 6} ${y1}h12M${x - 6} ${y2}h12`,
    x: x - 12,
    y: (y1 + y2) / 2,
    texto,
    emPe: true,
  });

  let quadro = '';
  let barras = '';
  const cotas = [vertical(0, h, -20, mm(A))];

  if (tipo === 'escada') {
    const { quantos, espelho } = degraus(m);
    quadro = `M0 ${h}L${w} 0`;
    for (let i = 1; i <= quantos; i++) {
      barras += `M${(i - 1) * PISADA * s} ${h - i * espelho * s}h${PISADA * s}`;
    }
    cotas.push(horizontal(0, w, h + 24, `${mm(comprimento)} de avanço`));
    cotas.push({
      linha: '',
      x: w / 2,
      y: -18,
      texto: `${quantos} degraus de ${mm(espelho)} · ${mm(L)} de largura`,
    });
  } else {
    const [lado, barra, margem] =
      tipo === 'portao' ? [50, 30, 50] : tipo === 'grade' ? [32, 13, 32] : [50, 50, 50];
    const { quantas, folga } = distribuir(L - 2 * margem, barra, e);
    const meios = Array.from(
      { length: quantas },
      (_, i) => (margem + folga * (i + 1) + barra * i + barra / 2) * s,
    );
    const borda = (lado / 2) * s;
    if (tipo === 'corrimao') {
      quadro = `M0 ${borda}H${w}` + [borda, ...meios, w - borda].map((x) => `M${x} 0V${h}`).join('');
      barras = `M0 ${h * 0.4}H${w}M0 ${h * 0.7}H${w}`;
    } else {
      quadro =
        `M${borda} 0V${h}M${w - borda} 0V${h}` +
        `M0 ${borda}H${w}M0 ${h / 2}H${w}M0 ${h - borda}H${w}`;
      barras = meios.map((x) => `M${x} ${borda}V${h - borda}`).join('');
    }
    cotas.push(horizontal(0, w, h + 24, mm(L)));
    // Primeiro vão: da borda do quadro até a primeira barra.
    const inicio = margem * s;
    cotas.push({
      ...horizontal(inicio, inicio + folga * s, -16, ''),
      y: -26,
      x: inicio,
      texto: `vão de ${mm(folga)}`,
    });
  }

  return { caixa: `-70 -50 ${w + 140} ${h + 110}`, quadro, barras, cotas };
}
