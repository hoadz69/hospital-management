<template>
  <RouterView />
</template>

<style>
*,
*::before,
*::after {
  box-sizing: border-box;
}

html {
  background: var(--color-surface-page, #F8FAFC);
  color: var(--color-text-primary, #0F172A);
  font-family: var(--font-family-sans, "Be Vietnam Pro", Inter, system-ui, -apple-system, sans-serif);
  -webkit-font-smoothing: antialiased;
  -moz-osx-font-smoothing: grayscale;
}

body {
  margin: 0;
  overflow-x: hidden;
  background: var(--color-surface-page, #F8FAFC);
  color: var(--color-text-primary, #0F172A);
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

/* Chuẩn hóa ô nhập liệu nền trắng sạch sẽ, viền rõ, focus màu Medical Teal */
input:not([type="checkbox"]):not([type="radio"]):not([type="color"]):not([type="file"]),
select,
textarea {
  background-color: #FFFFFF;
  border-color: var(--color-border-subtle, #E2E8F0);
  color: var(--color-text-primary, #0F172A);
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

input:not([type="checkbox"]):not([type="radio"]):not([type="color"]):not([type="file"]):focus,
select:focus,
textarea:focus {
  outline: none;
  border-color: var(--color-brand-primary, #0D9488);
  box-shadow: 0 0 0 3px color-mix(in srgb, var(--color-brand-primary, #0D9488) 18%, transparent);
}
</style>
