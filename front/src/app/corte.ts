/** Formato que o servidor calcula e o Razor escreve na página. */

export interface Pedaco {
  nome: string;
  comprimentoMm: number;
  inicioMm: number;
}

/** Barras cortadas exatamente do mesmo jeito. */
export interface GrupoBarras {
  vezes: number;
  pedacos: Pedaco[];
  discoMm: number;
  sobraMm: number;
  barraMm: number;
  daPrateleira: boolean;
}

export interface PlanoPerfil {
  perfil: string;
  barras: number;
  barrasNaOrdem: number;
  sobrasUsadas: number;
  sobraMm: number;
  minimoComprovado: boolean;
  grupos: GrupoBarras[];
}

export interface Trabalho {
  id: string;
  cliente: string;
  planoId: string;
  iniciado: boolean;
  salvoEm: string;
  cortadoEm: string | null;
  perfisSemPreco: string[];
  minimoMm: number;
  cortado: boolean;
  sobrasUsadas: number;
  materialMm: number;
  nome: string;
  tipo: 'portao' | 'grade' | 'escada' | 'corrimao';
  medida: string;
  barraMm: number;
  discoMm: number;
  perfis: PlanoPerfil[];
  barras: number;
  sobraMm: number;
  economiaBarras: number;
  economiaMm: number;
  economiaReais: number;
}

/** O que o Razor escreveu na página: os dados e o código que protege os formulários. */
export function lerPagina<T>(id: string): T | null {
  return JSON.parse(document.getElementById(id)?.textContent || 'null');
}

export function codigoDoFormulario(): string {
  const campo = document.querySelector<HTMLInputElement>('[name=__RequestVerificationToken]');
  return campo?.value ?? '';
}

export function metros(mm: number): string {
  return (mm / 1000).toLocaleString('pt-BR', { maximumFractionDigits: 1 });
}

export function reais(valor: number): string {
  return valor.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
}
