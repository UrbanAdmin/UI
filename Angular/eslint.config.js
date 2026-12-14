// @ts-check
// Lint rules for the web app (036-deterministic-engineering, FR-007, research R3/R7).
// - TypeScript: typescript-eslint recommended + angular-eslint tsRecommended (inline templates are linted too).
// - Templates: angular-eslint templateRecommended + templateAccessibility (accessible names, alt text, labels, valid ARIA).
// - Every rule runs at error severity: ESLint's bulk suppressions (eslint-suppressions.json) record errors only, so the baseline
//   covers every existing finding and anything new fails `npm run lint`.
// Existing findings are listed in eslint-suppressions.json and lowered later, never fixed in bulk; a finding that cannot be fixed is
// disabled at the narrowest scope with a reason: // eslint-disable-next-line <rule> -- <reason>
const { defineConfig } = require('eslint/config');
const tseslint = require('typescript-eslint');
const angular = require('angular-eslint');

/** @param {unknown} level */
const toError = (level) => {
  if (level === 'warn' || level === 1) return 'error';
  if (Array.isArray(level) && (level[0] === 'warn' || level[0] === 1))
    return ['error', ...level.slice(1)];
  return level;
};

/** @param {any[]} configs */
const asErrors = (configs) =>
  configs.flat().map((config) =>
    config.rules
      ? {
          ...config,
          rules: Object.fromEntries(
            Object.entries(config.rules).map(([rule, level]) => [rule, toError(level)]),
          ),
        }
      : config,
  );

module.exports = defineConfig([
  { ignores: ['dist/', '.angular/', 'coverage/', 'node_modules/', 'out-tsc/'] },
  {
    files: ['**/*.ts'],
    extends: asErrors([tseslint.configs.recommended, angular.configs.tsRecommended]),
    processor: angular.processInlineTemplates,
  },
  {
    files: ['**/*.html'],
    extends: asErrors([angular.configs.templateRecommended, angular.configs.templateAccessibility]),
  },
]);
