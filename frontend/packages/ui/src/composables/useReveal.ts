import {
  getCurrentScope,
  onMounted,
  onScopeDispose,
  readonly,
  ref,
  unref,
  watch,
  type MaybeRef,
  type Ref
} from "vue";

export type RevealOptions = {
  rootMargin?: string;
  threshold?: number | number[];
  once?: boolean;
  disabled?: MaybeRef<boolean>;
};

export type RevealControls<TElement extends Element> = {
  target: Ref<TElement | null>;
  isRevealed: Readonly<Ref<boolean>>;
  hasIntersected: Readonly<Ref<boolean>>;
  reset(): void;
};

function canUseIntersectionObserver(): boolean {
  return typeof window !== "undefined" && typeof window.IntersectionObserver === "function";
}

export function useReveal<TElement extends Element = HTMLElement>(
  options: RevealOptions = {}
): RevealControls<TElement> {
  const target = ref<TElement | null>(null) as Ref<TElement | null>;
  const isRevealed = ref(false);
  const hasIntersected = ref(false);
  let observer: IntersectionObserver | undefined;

  function disconnect(): void {
    observer?.disconnect();
    observer = undefined;
  }

  function revealImmediately(): void {
    isRevealed.value = true;
  }

  function connect(): void {
    disconnect();

    if (unref(options.disabled) || !canUseIntersectionObserver()) {
      revealImmediately();
      return;
    }

    const element = target.value;
    if (!element) {
      return;
    }

    observer = new IntersectionObserver(
      (entries) => {
        const entry = entries[0];
        if (!entry?.isIntersecting) {
          return;
        }

        hasIntersected.value = true;
        isRevealed.value = true;

        if (options.once ?? true) {
          disconnect();
        }
      },
      {
        rootMargin: options.rootMargin ?? "0px 0px -10% 0px",
        threshold: options.threshold ?? 0.16
      }
    );

    observer.observe(element);
  }

  function reset(): void {
    hasIntersected.value = false;
    isRevealed.value = false;
    connect();
  }

  onMounted(connect);

  watch(target, connect);

  if (getCurrentScope()) {
    onScopeDispose(disconnect);
  }

  return {
    target,
    isRevealed: readonly(isRevealed),
    hasIntersected: readonly(hasIntersected),
    reset
  };
}
