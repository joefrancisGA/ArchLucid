"use client";

import { useEffect } from "react";
import { usePathname } from "next/navigation";

import {
  helpTopicSlugFromPathname,
  resolveHelpTopicHashFragment,
} from "@/lib/help/help-topic-hash-aliases";

function openAncestorDetails(element: HTMLElement): void {
  let ancestor: HTMLElement | null = element;

  while (ancestor !== null) {
    if (ancestor instanceof HTMLDetailsElement) {
      ancestor.open = true;
    }

    ancestor = ancestor.parentElement;
  }
}

function openSectionDetails(element: HTMLElement): void {
  openAncestorDetails(element);

  const section = element.closest("section");

  if (section === null) {
    return;
  }

  // Heading ids often sit above collapsed bodies — open sibling disclosures in the same section.
  const nestedDetails = section.querySelectorAll("details");

  for (const details of nestedDetails) {
    details.open = true;
  }
}

function focusHashTarget(target: HTMLElement): void {
  if (!target.hasAttribute("tabindex")) {
    target.setAttribute("tabindex", "-1");
  }

  target.focus({ preventScroll: true });
}

function scrollToHashFragment(pathname: string): (() => void) | undefined {
  const rawHash = typeof window !== "undefined" ? window.location.hash.replace(/^#/, "").trim() : "";

  if (rawHash.length === 0) {
    return;
  }

  const topicSlug = helpTopicSlugFromPathname(pathname);
  const hash = resolveHelpTopicHashFragment(topicSlug, rawHash);

  if (hash !== rawHash && typeof window !== "undefined") {
    const nextUrl = `${window.location.pathname}${window.location.search}#${hash}`;

    window.history.replaceState(window.history.state, "", nextUrl);
  }

  const target = document.getElementById(hash);

  if (target === null) {
    return;
  }

  const scheduledPathname = window.location.pathname;
  const scheduledHash = window.location.hash;
  const isCurrentTarget = () =>
    target.isConnected && window.location.pathname === scheduledPathname && window.location.hash === scheduledHash;
  let focusFrame: number | undefined;

  // Defer DOM opens until after mount so HelpLazyDetails toggle handlers do not setState mid-commit.
  const openFrame = window.requestAnimationFrame(() => {
    if (!isCurrentTarget()) {
      return;
    }

    // Expand collapsed help disclosures so TOC / search deep links are not hidden (TB-1043).
    openSectionDetails(target);
    window.dispatchEvent(new Event("archlucid:help-hash-scroll"));

    focusFrame = window.requestAnimationFrame(() => {
      if (!isCurrentTarget()) {
        return;
      }

      const reduceMotion = window.matchMedia?.("(prefers-reduced-motion: reduce)").matches;
      target.scrollIntoView({ behavior: reduceMotion ? "auto" : "smooth", block: "start" });
      focusHashTarget(target);
    });
  });

  return () => {
    window.cancelAnimationFrame(openFrame);

    if (focusFrame !== undefined) {
      window.cancelAnimationFrame(focusFrame);
    }
  };
}

/** Scrolls to `#fragment` after documentation search or in-page hash navigation. */
export function HelpTopicHashScroll(): null {
  const pathname = usePathname();

  useEffect(() => {
    let cancelScroll = scrollToHashFragment(pathname);

    const onHashChange = (): void => {
      cancelScroll?.();
      cancelScroll = scrollToHashFragment(pathname);
    };

    window.addEventListener("hashchange", onHashChange);

    return () => {
      window.removeEventListener("hashchange", onHashChange);
      cancelScroll?.();
    };
  }, [pathname]);

  return null;
}
