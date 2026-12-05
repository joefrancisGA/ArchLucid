/** Match the existing reduced-motion scroll style for imperative section jumps. */
export function marketingSectionScrollBehavior(): ScrollBehavior {
  return window.matchMedia?.("(prefers-reduced-motion: reduce)").matches ? "auto" : "smooth";
}
