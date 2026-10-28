import js from '@eslint/js';
import tseslint from 'typescript-eslint';

export default tseslint.config(
  { ignores: ['lib/**', 'levels/**'] },
  js.configs.recommended,
  ...tseslint.configs.recommended,
);
