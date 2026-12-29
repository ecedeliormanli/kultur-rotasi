import { ApplicationConfig, isDevMode, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { provideTransloco } from '@jsverse/transloco';
import { routes } from './app.routes';
import { languages } from './core/language.service';
import { TranslocoHttpLoader } from './core/transloco-loader';
import { authInterceptor } from './core/auth.interceptor';
import { demoApiInterceptor } from './demo/demo-api.interceptor';
import { environment } from '../environments/environment';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(
      withFetch(),
      // The token is added first; in the GitHub Pages demo /api requests are then answered in the browser
      withInterceptors(
        environment.demo ? [authInterceptor, demoApiInterceptor] : [authInterceptor],
      ),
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
