<template>
  <RouterView />
</template>

<style>
* {
  box-sizing: border-box;
}

html {
  background: var(--color-surface-page);
  color: var(--color-text-primary);
  font-family: Inter, system-ui, sans-serif;
}

body {
  margin: 0;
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
