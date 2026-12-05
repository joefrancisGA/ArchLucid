/** A server hydration read must not replace a newer (or still pending) local choice. */
export function createPreferenceHydrationGuard() {
  let generation = 0;
  let pendingWrites = 0;

  return {
    capture: () => pendingWrites === 0 ? generation : null,
    canApply: (ticket: number | null) =>
      ticket !== null && ticket === generation && pendingWrites === 0,
    beginUserWrite: () => {
      generation += 1;
      pendingWrites += 1;
    },
    endUserWrite: () => {
      pendingWrites = Math.max(0, pendingWrites - 1);
    },
    resetForTests: () => {
      generation += 1;
      pendingWrites = 0;
    },
  };
}
