import { computed, isRef, ref, watch, type ComputedRef, type MaybeRef, type Ref } from "vue";

export type CommandPaletteBaseItem = {
  id: string;
  label: string;
  meta?: string;
  keywords?: readonly string[];
  disabled?: boolean;
};

export type CommandPaletteBaseSection<TItem extends CommandPaletteBaseItem = CommandPaletteBaseItem> = {
  id: string;
  label: string;
  items: readonly TItem[];
};

export type CommandPaletteOptions<
  TItem extends CommandPaletteBaseItem,
  TSection extends CommandPaletteBaseSection<TItem>
> = {
  sections?: MaybeRef<readonly TSection[]>;
  query?: MaybeRef<string>;
  itemToSearchText?: (item: TItem, section: TSection) => string;
};

export type CommandPaletteControls<
  TItem extends CommandPaletteBaseItem,
  TSection extends CommandPaletteBaseSection<TItem>
> = {
  query: Ref<string>;
  activeIndex: Ref<number>;
  filteredSections: ComputedRef<TSection[]>;
  enabledItems: ComputedRef<TItem[]>;
  activeItem: ComputedRef<TItem | undefined>;
  setQuery(value: string): void;
  resetActive(): void;
  moveActive(delta: number): void;
};

function defaultItemToSearchText<TItem extends CommandPaletteBaseItem>(item: TItem): string {
  return [item.label, item.meta, ...(item.keywords ?? [])].filter(Boolean).join(" ");
}

function toQueryRef(query?: MaybeRef<string>): Ref<string> {
  if (isRef(query)) {
    return query;
  }

  return ref(query ?? "");
}

export function useCommandPalette<
  TItem extends CommandPaletteBaseItem = CommandPaletteBaseItem,
  TSection extends CommandPaletteBaseSection<TItem> = CommandPaletteBaseSection<TItem>
>(options: CommandPaletteOptions<TItem, TSection> = {}): CommandPaletteControls<TItem, TSection> {
  const query = toQueryRef(options.query);
  const activeIndex = ref(0);

  const filteredSections = computed<TSection[]>(() => {
    const normalizedQuery = query.value.trim().toLowerCase();
    const sections = isRef(options.sections) ? options.sections.value : (options.sections ?? []);

    if (!normalizedQuery) {
      return sections.map((section) => ({ ...section, items: [...section.items] }) as TSection);
    }

    return sections
      .map((section) => {
        const items = section.items.filter((item) => {
          const searchText = options.itemToSearchText?.(item, section) ?? defaultItemToSearchText(item);

          return searchText.toLowerCase().includes(normalizedQuery);
        });

        return { ...section, items } as TSection;
      })
      .filter((section) => section.items.length > 0);
  });

  const enabledItems = computed<TItem[]>(() =>
    filteredSections.value.flatMap((section) => section.items.filter((item) => !item.disabled))
  );

  const activeItem = computed<TItem | undefined>(() => enabledItems.value[activeIndex.value]);

  function clampActiveIndex(): void {
    activeIndex.value = Math.min(Math.max(activeIndex.value, 0), Math.max(enabledItems.value.length - 1, 0));
  }

  function setQuery(value: string): void {
    query.value = value;
  }

  function resetActive(): void {
    activeIndex.value = 0;
  }

  function moveActive(delta: number): void {
    const itemCount = enabledItems.value.length;
    if (itemCount === 0) {
      activeIndex.value = 0;
      return;
    }

    activeIndex.value = (activeIndex.value + delta + itemCount) % itemCount;
  }

  watch([query, filteredSections], () => {
    clampActiveIndex();
  });

  return {
    query,
    activeIndex,
    filteredSections,
    enabledItems,
    activeItem,
    setQuery,
    resetActive,
    moveActive
  };
}
