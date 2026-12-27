import react from 'eslint-plugin-react';
import reactHooks from 'eslint-plugin-react-hooks';
import tseslint from 'typescript-eslint';

export default tseslint.config(
  { ignores: ['dist', 'mock', 'src/api/schema.d.ts', '*.config.*'] },
  ...tseslint.configs.strictTypeChecked,
  { languageOptions: { parserOptions: { projectService: true, tsconfigRootDir: import.meta.dirname } }, linterOptions: { reportUnusedDisableDirectives: 'error' } },
  {
    files: ['src/**/*.tsx'],
    plugins: { react, 'react-hooks': reactHooks },
    settings: { react: { version: '19' } },
    rules: { ...reactHooks.configs.recommended.rules, 'react/jsx-no-literals': 'error', '@typescript-eslint/restrict-template-expressions': ['error', { allowNumber: true }] },
  },
  {
    files: ['src/**/*View.tsx'],
    rules: { 'no-restricted-syntax': ['error', { selector: 'CallExpression[callee.name=/^use(?!Translation$|Id$)/]', message: 'A View only renders. Move state and data to a useXBehavior hook.' }] },
  },
);
