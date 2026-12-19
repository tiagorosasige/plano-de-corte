import { Type } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';
import { Bancada } from './app/bancada';
import { Montar } from './app/montar';
import { Sobras } from './app/sobras';

// A página do Razor diz qual tela quer pelo elemento que escreve.
const telas: Record<string, Type<unknown>> = {
  'app-montar': Montar,
  'app-oficina': Bancada,
  'app-sobras': Sobras,
};
const elemento = Object.keys(telas).find((nome) => document.querySelector(nome));

bootstrapApplication(elemento ? telas[elemento] : App, appConfig).catch((err) => console.error(err));
