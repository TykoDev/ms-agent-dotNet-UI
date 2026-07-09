import js from '@eslint/js'
import pluginVue from 'eslint-plugin-vue'
import globals from 'globals'

export default [
  {
    ignores: ['dist/**', 'node_modules/**'],
  },
  js.configs.recommended,
  // 'essential' = Vue's Priority-A rules (catch real bugs) without the heavy
  // formatting/style rules in 'strongly-recommended'/'recommended'. Formatting is
  // intentionally left to the editor (no Prettier in this project).
  ...pluginVue.configs['flat/essential'],
  {
    languageOptions: {
      ecmaVersion: 'latest',
      sourceType: 'module',
      globals: {
        ...globals.browser,
      },
    },
  },
]
