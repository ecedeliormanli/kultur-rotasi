import { ApplicationConfig, isDevMode, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { provideTransloco } from '@jsverse/transloco';
import { routes } from './app.routes';
import { languages } from './core/language.service';
import { TranslocoHttpLoader } from './core/transloco-loader';
import { demoApiInterceptor } from './demo/demo-api.interceptor';
import { environment } from '../environments/environment';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(
      withFetch(),
      // The GitHub Pages demo has no backend: /api requests are answered in the browser
      withInterceptors(environment.demo ? [demoApiInterceptor] : []),
    ),
    provideTransloco({
      config: {
        availableLangs: [...languages],
        defaultLang: 'tr',
        reRenderOnLangChange: true,
        prodMode: !isDevMode(),
      },
      loader: TranslocoHttpLoader,
    }),
  ],
};
