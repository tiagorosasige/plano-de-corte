/** A ordem dos cortes na bancada: uma barra de cada vez, um pedaço de cada vez. */
import type { Pedaco, Trabalho } from './corte';

export interface Barra {
  perfil: string;
  barraMm: number;
  daPrateleira: boolean;
  pedacos: Pedaco[];
  sobraMm: number;
}

export function barrasDoPlano(trabalho: Trabalho): Barra[] {
  return trabalho.perfis.flatMap((p) =>
    p.grupos.flatMap((g) =>
      Array.from({ length: g.vezes }, () => ({
        perfil: p.perfil,
        barraMm: g.barraMm,
        daPrateleira: g.daPrateleira,
        pedacos: g.pedacos,
        sobraMm: g.sobraMm,
      })),
    ),
  );
}

/** Onde a pessoa está depois de tantos cortes. Devolve null quando acabou. */
export function posicao(barras: Barra[], feitos: number) {
  let resto = feitos;
  for (let barra = 0; barra < barras.length; barra++) {
    const quantos = barras[barra].pedacos.length;
    if (resto < quantos) return { barra, pedaco: resto };
    resto -= quantos;
  }
  return null;
}

/** Pontas a guardar, somadas por perfil e medida. */
export function paraGuardar(barras: Barra[], minimoMm: number) {
  const pontas = new Map<string, { perfil: string; comprimentoMm: number; quantas: number }>();
  for (const { perfil, sobraMm } of barras) {
    if (sobraMm < minimoMm) continue;
    const chave = `${perfil}|${sobraMm}`;
    const ponta = pontas.get(chave) ?? { perfil, comprimentoMm: sobraMm, quantas: 0 };
    ponta.quantas++;
    pontas.set(chave, ponta);
  }
  return [...pontas.values()];
}
