<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, ref, watch } from "vue";
import { CornerDownLeft, Search, X } from "lucide-vue-next";
import { useFocusTrap, useReducedMotion } from "../composables";

type CommandPaletteTone = "default" | "primary" | "success" | "warning" | "danger" | "info" | "neutral";

type CommandPaletteItem = {
  id: string;
  label: string;
  meta?: string;
  hint?: string;
  icon?: string;
  disabled?: boolean;
  tone?: CommandPaletteTone;
};

type CommandPaletteSection = {
  id: string;
  label: string;
  items: CommandPaletteItem[];
};

const props = withDefaults(
  defineProps<{
    open: boolean;
    query: string;
    sections: CommandPaletteSection[];
    placeholder?: string;
    loading?: boolean;
    emptyLabel?: string;
    emptyHelper?: string;
    closeLabel?: string;
    autofocus?: boolean;
  }>(),
  {
    placeholder: "Tìm kiếm thao tác hoặc chuyển trang nhanh...",
    loading: false,
    emptyLabel: "Không có kết quả phù hợp.",
    emptyHelper: undefined,
    closeLabel: "ESC",
    autofocus: true
  }
);

const emit = defineEmits<{
  close: [];
  select: [item: CommandPaletteItem];
  "update:query": [value: string];
}>();

const panelRef = ref<HTMLElement | null>(null);
const bodyRef = ref<HTMLElement | null>(null);
const inputRef = ref<HTMLInputElement | null>(null);
const activeIndex = ref(0);
const previousBodyOverflow = ref<string | undefined>();
const { prefersReducedMotion } = useReducedMotion();

const enabledItems = computed(() =>
  props.sections.flatMap((section) => section.items).filter((item) => !item.disabled)
);

const hasItems = computed(() => props.sections.some((section) => section.items.length > 0));

const focusTrap = useFocusTrap(panelRef, {
  initialFocus: inputRef,
  restoreFocus: true,
  onEscape: () => emit("close")
});

function clampActiveIndex(): void {
  const maxIndex = Math.max(enabledItems.value.length - 1, 0);
  activeIndex.value = Math.min(Math.max(activeIndex.value, 0), maxIndex);
}

function itemActiveIndex(item: CommandPaletteItem): number {
  return enabledItems.value.findIndex((enabledItem) => enabledItem.id === item.id);
}

async function scrollActiveRowIntoView(): Promise<void> {
  await nextTick();
  const activeEl = bodyRef.value?.querySelector<HTMLElement>(".command-palette__row.is-active");
  activeEl?.scrollIntoView({ block: "nearest" });
}

function moveActive(delta: number): void {
  if (enabledItems.value.length === 0) {
    return;
  }

  const nextIndex = (activeIndex.value + delta + enabledItems.value.length) % enabledItems.value.length;
  activeIndex.value = nextIndex;
  void scrollActiveRowIntoView();
}

function clearQuery(): void {
  emit("update:query", "");
  inputRef.value?.focus();
}

function selectItem(item: CommandPaletteItem): void {
  if (item.disabled) {
    return;
  }

  emit("select", item);
}

function selectActiveItem(): void {
  const item = enabledItems.value[activeIndex.value];
  if (item) {
    selectItem(item);
  }
}

function handleKeydown(event: KeyboardEvent): void {
  if (event.key === "ArrowDown") {
    event.preventDefault();
    moveActive(1);
    return;
  }

  if (event.key === "ArrowUp") {
    event.preventDefault();
    moveActive(-1);
    return;
  }

  if (event.key === "Enter") {
    event.preventDefault();
    selectActiveItem();
  }
}

watch(
  () => [props.query, props.sections] as const,
  () => {
    activeIndex.value = 0;
    clampActiveIndex();
  },
  { deep: true }
);

watch(
  () => props.open,
  async (open) => {
    if (typeof document !== "undefined") {
      if (open) {
        previousBodyOverflow.value = document.body.style.overflow;
        document.body.style.overflow = "hidden";
      } else if (previousBodyOverflow.value !== undefined) {
        document.body.style.overflow = previousBodyOverflow.value;
        previousBodyOverflow.value = undefined;
      }
    }

    if (open) {
      await nextTick();
      activeIndex.value = 0;
      clampActiveIndex();
      focusTrap.activate();
    } else {
      focusTrap.deactivate();
    }
  },
  { immediate: true }
);

onBeforeUnmount(() => {
  if (typeof document !== "undefined" && previousBodyOverflow.value !== undefined) {
    document.body.style.overflow = previousBodyOverflow.value;
  }
});
</script>

<template>
  <Teleport to="body">
    <div
      v-if="open"
      class="command-palette"
      :class="{ 'command-palette--reduced-motion': prefersReducedMotion }"
      role="dialog"
      aria-modal="true"
      @click.self="$emit('close')"
    >
      <section ref="panelRef" class="command-palette__panel" aria-label="Bảng lệnh nhanh" tabindex="-1">
        <header class="command-palette__search">
          <Search :size="18" :stroke-width="2" class="command-palette__search-icon" aria-hidden="true" />
          <input
            ref="inputRef"
            :autofocus="autofocus"
            type="search"
            aria-label="Tìm kiếm trong bảng lệnh"
            :value="query"
            :placeholder="placeholder"
            @input="$emit('update:query', ($event.target as HTMLInputElement).value)"
            @keydown="handleKeydown"
          />
          <button
            v-if="query.length > 0"
            type="button"
            class="command-palette__clear"
            aria-label="Xóa từ khóa tìm kiếm"
            @click="clearQuery"
          >
            <X :size="15" :stroke-width="2" aria-hidden="true" />
          </button>
          <kbd>{{ closeLabel }}</kbd>
        </header>

        <div v-if="loading" class="command-palette__state">Đang tải dữ liệu...</div>

        <div v-else-if="!hasItems" class="command-palette__state">
          <strong>{{ emptyLabel }}</strong>
          <p v-if="emptyHelper">{{ emptyHelper }}</p>
        </div>

        <div v-else ref="bodyRef" class="command-palette__body" role="listbox" aria-label="Danh sách lệnh">
          <section v-for="section in sections" :key="section.id" class="command-palette__section">
            <p v-if="section.items.length > 0" class="command-palette__section-title">{{ section.label }}</p>
            <button
              v-for="item in section.items"
              :key="item.id"
              type="button"
              class="command-palette__row"
              :class="{ 'is-active': itemActiveIndex(item) === activeIndex }"
              :data-tone="item.tone ?? 'default'"
              :disabled="item.disabled"
              :aria-disabled="item.disabled"
              :aria-selected="itemActiveIndex(item) === activeIndex"
              role="option"
              @click="selectItem(item)"
              @mouseenter="!item.disabled && (activeIndex = Math.max(itemActiveIndex(item), 0))"
            >
              <span class="command-palette__row-dot" aria-hidden="true"></span>
              <strong class="command-palette__row-label">{{ item.label }}</strong>
              <span class="command-palette__row-trailing">
                <small v-if="item.hint ?? item.meta">{{ item.hint ?? item.meta }}</small>
                <span
                  v-if="itemActiveIndex(item) === activeIndex && !item.disabled"
                  class="command-palette__enter-icon"
                  aria-hidden="true"
                >
                  <CornerDownLeft :size="14" :stroke-width="2" />
                </span>
              </span>
            </button>
          </section>
        </div>

        <footer class="command-palette__footer" aria-hidden="true">
          <span><kbd>↑</kbd><kbd>↓</kbd> Di chuyển</span>
          <span class="command-palette__footer-sep">·</span>
          <span><kbd>Enter</kbd> Chọn</span>
          <span class="command-palette__footer-sep">·</span>
          <span><kbd>ESC</kbd> Đóng</span>
        </footer>
      </section>
    </div>
  </Teleport>
</template>

<style scoped>
.command-palette {
  position: fixed;
  inset: 0;
  z-index: 100;
  display: flex;
  align-items: flex-start;
  justify-content: center;
  padding-top: min(18vh, 168px);
  background: rgba(15, 23, 42, 0.48);
  backdrop-filter: blur(5px);
  animation: command-palette-fade-in 160ms var(--motion-ease-standard, ease) both;
}

.command-palette__panel {
  width: min(640px, calc(100vw - 32px));
  max-height: min(540px, calc(100vh - 80px));
  display: flex;
  flex-direction: column;
  overflow: hidden;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: var(--radius-card-lg, 20px);
  background: var(--color-surface-elevated, #FFFFFF);
  box-shadow: var(--shadow-elevation-3);
  outline: none;
  animation: command-palette-panel-in 160ms var(--motion-ease-standard, ease) both;
}

.command-palette__search {
  display: flex;
  align-items: center;
  gap: var(--space-3, 12px);
  min-height: 58px;
  flex-shrink: 0;
  border-bottom: 1px solid var(--color-border-subtle, #E2E8F0);
  padding: 0 var(--space-5, 20px);
  color: var(--color-text-secondary);
}

.command-palette__search-icon {
  flex: 0 0 auto;
  color: var(--color-brand-primary, #0D9488);
}

.command-palette__search input {
  flex: 1 1 auto;
  min-width: 0;
  width: 100%;
  border: 0;
  outline: 0;
  box-shadow: none;
  background: transparent;
  color: var(--color-text-primary);
  font-size: 15px;
}

.command-palette__search input::-webkit-search-cancel-button,
.command-palette__search input::-webkit-search-decoration {
  -webkit-appearance: none;
  appearance: none;
}

.command-palette__search input:focus,
.command-palette__search input:focus-visible {
  outline: none;
  border: 0;
  box-shadow: none;
}

.command-palette__clear {
  width: 28px;
  height: 28px;
  flex: 0 0 auto;
  display: inline-grid;
  place-items: center;
  border: 0;
  border-radius: var(--radius-sm, 8px);
  background: transparent;
  color: var(--color-text-muted);
  cursor: pointer;
  transition: background-color 120ms ease, color 120ms ease;
}

.command-palette__clear:hover {
  background: var(--color-surface-muted, #F1F5F9);
  color: var(--color-text-primary);
}

.command-palette__clear:focus-visible {
  outline: none;
  box-shadow: var(--shadow-focus-ring);
}

kbd {
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: var(--radius-xs, 6px);
  padding: 3px 7px;
  background: var(--color-surface-page, #F8FAFC);
  color: var(--color-text-secondary);
  font-family: var(--font-family-mono);
  font-size: 11px;
  font-weight: 600;
  line-height: 14px;
}

.command-palette__body {
  flex: 1 1 auto;
  overflow-y: auto;
  padding: var(--space-2, 8px);
}

.command-palette__section {
  padding: var(--space-1, 4px) 0 var(--space-2, 8px);
}

.command-palette__section-title {
  margin: 0;
  padding: var(--space-1, 4px) var(--space-3, 12px) var(--space-2, 8px);
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.04em;
  text-transform: uppercase;
}

.command-palette__row {
  width: 100%;
  min-height: 42px;
  display: grid;
  grid-template-columns: 8px minmax(0, 1fr) auto;
  gap: 10px;
  align-items: center;
  border: 0;
  border-radius: var(--radius-md, 10px);
  padding: 8px var(--space-3, 12px);
  background: transparent;
  color: var(--color-text-primary);
  cursor: pointer;
  font: inherit;
  text-align: left;
  transition:
    background-color var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease),
    color var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease);
}

.command-palette__row:hover,
.command-palette__row:focus-visible,
.command-palette__row.is-active {
  background: color-mix(in srgb, var(--row-color, var(--color-brand-primary)) 10%, var(--color-surface-elevated));
  outline: none;
}

.command-palette__row-dot {
  width: 6px;
  height: 6px;
  border-radius: 999px;
  background: var(--color-border-strong, #CBD5E1);
  transition: background-color 120ms ease;
}

.command-palette__row.is-active .command-palette__row-dot {
  background: var(--row-color, var(--color-brand-primary));
}

.command-palette__row:disabled {
  cursor: not-allowed;
  opacity: 0.56;
}

.command-palette__row-label {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  font-size: 14px;
  font-weight: 600;
  white-space: nowrap;
}

.command-palette__row-trailing {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  flex-shrink: 0;
}

.command-palette__row small {
  color: var(--color-text-muted);
  font-size: 12px;
  white-space: nowrap;
}

.command-palette__enter-icon {
  width: 24px;
  height: 24px;
  display: inline-grid;
  place-items: center;
  border-radius: var(--radius-xs, 6px);
  background: var(--color-surface-elevated, #FFFFFF);
  border: 1px solid color-mix(in srgb, var(--row-color, var(--color-brand-primary)) 28%, var(--color-border-subtle));
  color: var(--row-color, var(--color-brand-primary-strong, #0F766E));
}

.command-palette__state {
  display: grid;
  gap: var(--space-2, 8px);
  padding: var(--space-8, 32px) var(--space-5, 20px);
  color: var(--color-text-secondary);
  text-align: center;
}

.command-palette__state strong,
.command-palette__state p {
  margin: 0;
}

.command-palette__footer {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  flex-shrink: 0;
  border-top: 1px solid var(--color-border-subtle, #E2E8F0);
  padding: 10px var(--space-5, 20px);
  background: var(--color-surface-page, #F8FAFC);
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 500;
}

.command-palette__footer span {
  display: inline-flex;
  align-items: center;
  gap: 5px;
}

.command-palette__footer-sep {
  color: var(--color-border-strong, #CBD5E1);
}

.command-palette__row[data-tone="primary"] {
  --row-color: var(--color-brand-primary);
}

.command-palette__row[data-tone="success"] {
  --row-color: var(--color-status-success);
}

.command-palette__row[data-tone="warning"] {
  --row-color: var(--color-status-warning);
}

.command-palette__row[data-tone="danger"] {
  --row-color: var(--color-status-danger);
}

.command-palette__row[data-tone="info"] {
  --row-color: var(--color-status-info);
}

.command-palette__row[data-tone="neutral"] {
  --row-color: var(--color-status-draft);
}

@keyframes command-palette-fade-in {
  from {
    opacity: 0;
  }
  to {
    opacity: 1;
  }
}

@keyframes command-palette-panel-in {
  from {
    opacity: 0;
    transform: translateY(-8px) scale(0.985);
  }
  to {
    opacity: 1;
    transform: translateY(0) scale(1);
  }
}

@media (max-width: 720px) {
  .command-palette {
    padding-top: var(--space-6, 24px);
  }
}

@media (prefers-reduced-motion: reduce) {
  .command-palette,
  .command-palette__panel,
  .command-palette__row {
    scroll-behavior: auto;
    transition: none;
    animation: none;
  }
}

.command-palette--reduced-motion,
.command-palette--reduced-motion .command-palette__panel {
  animation: none;
}
</style>
