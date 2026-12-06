<template>
  <RouterView />
</template>

<style>
*,
*::before,
*::after {
  box-sizing: border-box;
}

html,
body {
  margin: 0;
  min-height: 100dvh;
  overflow-x: clip;
  background: var(--color-surface-page, #F8FAFC);
  color: var(--color-text-primary, #0F172A);
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, -apple-system, sans-serif);
  -webkit-font-smoothing: antialiased;
  -moz-osx-font-smoothing: grayscale;
}

button,
input,
select,
textarea {
  font: inherit;
}

a {
  color: inherit;
  text-decoration: none;
}
</style>
