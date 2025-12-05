import { platformBrowserDynamic } from '@angular/platform-browser-dynamic';
import { AppModule } from './app/app.module';

/** Bootstraps the Angular application using the browser-dynamic platform. */
platformBrowserDynamic().bootstrapModule(AppModule)
  .catch(err => console.error(err));
