import { act, fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { MarketingResourcesMenu } from "@/components/marketing/MarketingResourcesMenu";
import { SEE_IT_PAGE_TITLE } from "@/lib/see-it-page-copy";

describe("MarketingResourcesMenu", () => {
  it("closes when another marketing nav item is selected", () => {
    render(
      <>
        <a href="/pricing#pricing-quote-request">Request demo</a>
        <MarketingResourcesMenu seeItLinked={false} />
      </>,
    );

    fireEvent.click(screen.getByRole("button", { name: /resources/i }));

    expect(screen.getByRole("group", { name: "Resource links" })).toBeInTheDocument();

    fireEvent.pointerDown(screen.getByRole("link", { name: /request demo/i }));

    expect(screen.queryByRole("group", { name: "Resource links" })).not.toBeInTheDocument();
  });

  it("closes when a resource link is selected", () => {
    render(<MarketingResourcesMenu seeItLinked />);

    fireEvent.click(screen.getByRole("button", { name: /resources/i }));
    fireEvent.click(screen.getByRole("link", { name: SEE_IT_PAGE_TITLE }));

    expect(screen.queryByRole("group", { name: "Resource links" })).not.toBeInTheDocument();
  });

  it("returns focus to the Resources trigger when Escape closes the menu", () => {
    render(<MarketingResourcesMenu seeItLinked />);

    const trigger = screen.getByRole("button", { name: /resources/i });
    fireEvent.click(trigger);

    const menuItem = screen.getByRole("link", { name: SEE_IT_PAGE_TITLE });
    menuItem.focus();
    fireEvent.keyDown(menuItem, { key: "Escape" });

    expect(screen.queryByRole("group", { name: "Resource links" })).not.toBeInTheDocument();
    expect(document.activeElement).toBe(trigger);
  });

  it("keeps resource links in the regular Tab order and closes when focus leaves", () => {
    render(<><MarketingResourcesMenu seeItLinked={false} /><button type="button">Next section</button></>);
    const trigger = screen.getByRole("button", { name: /resources/i });
    trigger.focus();
    fireEvent.click(trigger, { detail: 0 });
    expect(trigger).toHaveFocus();
    const firstLink = screen.getByRole("link", { name: "Product FAQ" });
    expect(firstLink.tabIndex).toBe(0);
    firstLink.focus();
    expect(firstLink).toHaveFocus();
    act(() => screen.getByRole("button", { name: "Next section" }).focus());
    expect(trigger).toHaveAttribute("aria-expanded", "false");
  });

  it("lists Why SecureNow and SecureNow sample in the resources menu", () => {
    render(<MarketingResourcesMenu seeItLinked={false} />);

    fireEvent.click(screen.getByRole("button", { name: /resources/i }));

    expect(screen.getByRole("link", { name: "Why SecureNow" })).toHaveAttribute(
      "href",
      "/why-securenow",
    );
    expect(screen.getByRole("link", { name: "SecureNow SKU card" })).toHaveAttribute(
      "href",
      "/securenow-sku",
    );
    expect(screen.getByRole("link", { name: "SecureNow sample" })).toHaveAttribute(
      "href",
      "/securenow-sample",
    );
  });
});
