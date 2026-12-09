// The shared lint rules for every TypeScript workspace. A workspace's eslint.config.js only adds its own ignores.
import js from '@eslint/js';
import prettier from 'eslint-config-prettier';
import reactHooks from 'eslint-plugin-react-hooks';
import reactRefresh from 'eslint-plugin-react-refresh';
import globals from 'globals';
import tseslint from 'typescript-eslint';

export function config({ ignores = [] } = {}) {
  return tseslint.config(
    { ignores: ['dist', 'coverage', ...ignores] },
    {
      extends: [js.configs.recommended, ...tseslint.configs.strict, prettier],
      files: ['**/*.{ts,tsx}'],
      languageOptions: { ecmaVersion: 2023, globals: globals.browser },
      plugins: { 'react-hooks': reactHooks, 'react-refresh': reactRefresh },
      rules: {
        ...reactHooks.configs.recommended.rules,
        'react-refresh/only-export-components': ['warn', { allowConstantExport: true }],
        'no-console': ['error', { allow: ['warn', 'error'] }],
        // TypeScript enums do not survive erasableSyntaxOnly; mirror backend enums as `as const` objects.
        'no-restricted-syntax': [
          'error',
          { selector: 'TSEnumDeclaration', message: 'Use an `as const` object.' },
        ],
        '@typescript-eslint/no-explicit-any': 'error',
        '@typescript-eslint/consistent-type-imports': 'error',
      },
    },
  );
}
