import i18next from 'i18next';
import { initReactI18next } from 'react-i18next';
import en from './en.json';

await i18next.use(initReactI18next).init({
  lng: 'en',
  resources: { en: { translation: en } },
  keySeparator: '.',
  interpolation: { escapeValue: false },
});

export { i18next };
