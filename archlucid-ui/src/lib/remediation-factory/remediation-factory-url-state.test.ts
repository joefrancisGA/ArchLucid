import { describe, expect, it } from "vitest";

import {
  parseRemediationFactoryUrlStateFromSearch,
  remediationFactoryUrlStateToSearchParams,
  remediationFactoryHrefFromSearch,
  REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM,
  REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM,
  REMEDIATION_FACTORY_SELECTED_FINDING_PARAM,
  REMEDIATION_FACTORY_SELECTED_PATH_PARAM,
  REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM,
} from "@/lib/remediation-factory/remediation-factory-url-state";

describe("remediation-factory-url-state", () => {
  it("round-trips selection and snapshot pair", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const fromSnapshot = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toSnapshot = "dddddddd-dddd-dddd-dddd-dddddddddddd";

    const params = remediationFactoryUrlStateToSearchParams({
      selectedFindingId: findingId,
      selectedPathId: pathId,
      fromSnapshotId: fromSnapshot,
      toSnapshotId: toSnapshot,
      metricsSummaryOpen: true,
    });

    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBe(findingId);
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBe(pathId);
    expect(params.get(REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM)).toBe(fromSnapshot);
    expect(params.get(REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM)).toBe(toSnapshot);

    const parsed = parseRemediationFactoryUrlStateFromSearch(params.toString());

    expect(parsed).toEqual({
      selectedFindingId: findingId,
      selectedPathId: pathId,
      fromSnapshotId: fromSnapshot,
      toSnapshotId: toSnapshot,
      metricsSummaryOpen: true,
    });
  });

  it("trims padded finding id on write", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const params = remediationFactoryUrlStateToSearchParams({
      selectedFindingId: `  ${findingId}  `,
      selectedPathId: null,
      fromSnapshotId: null,
      toSnapshotId: null,
      metricsSummaryOpen: false,
    });

    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBe(findingId);
  });

  it("drops whitespace-only finding id instead of writing blank param", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: "   ",
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=stale`,
    );

    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
  });

  it("clears empty selection params", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=old`,
    );

    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
  });




  it("treats negative zero metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=-0`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("drops padded off metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=  off  &foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });
  it("treats decimal one metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1.0`).metricsSummaryOpen,
    ).toBe(true);
  });


  it("replaces zero metrics token with canonical one when writing open state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });
  it("drops padded one metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=  1  &foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });
  it("treats plus-prefixed one metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=+1`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("canonicalizes true metrics token to 1 when writing open state from a true base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=true&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });
  it("treats leading-zero one metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=01`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("canonicalizes metrics open to 1 when writing open state from a false base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=false`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });

  it("treats scientific-notation one metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1e0`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1.0e+0`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1.0e%2B0`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats negative-exponent scientific one metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=10e-1`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=100e-2`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1e-1`).metricsSummaryOpen,
    ).toBe(false);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=2e-0`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("treats leading-minus metrics disclosure tokens as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=-1`).metricsSummaryOpen,
    ).toBe(false);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=-1.0`).metricsSummaryOpen,
    ).toBe(false);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=-true`).metricsSummaryOpen,
    ).toBe(false);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=-10e-1`).metricsSummaryOpen,
    ).toBe(false);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=%EF%BC%8D1`).metricsSummaryOpen,
    ).toBe(false);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1e%2B1`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("treats NFKC fullwidth ON metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\uFF4F\uFF4E`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("drops radix-one metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0b1&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });
  it("treats NFKC fullwidth one metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\uFF11`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats enclosed-digit one metrics disclosure tokens as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u2474`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u24F5`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u2776`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats roman numeral one metrics disclosure tokens as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u2160`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u2170`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats roman numeral two metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u2161`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("treats NFKC fullwidth TRUE metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\uFF54\uFF52\uFF55\uFF45`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("canonicalizes scientific-one open token to 1 when writing open state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1e0&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats enclosed-digit two metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u24F6`).metricsSummaryOpen,
    ).toBe(false);
  });
  it("treats tortoise-shell bracket one metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u30141\u3015`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats CJK and hangzhou one metrics disclosure tokens as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u3021`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u4E00`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u3192`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("rejects CJK two metrics disclosure token on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u4E8C`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("drops CJK one metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u4E00&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats fullwidth NO metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\uFF2E\uFF4F`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("canonicalizes hangzhou-one open token to 1 when writing open state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u3021&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats unicode decimal one metrics disclosure tokens as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0661`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u09E7`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0E51`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("rejects unicode decimal two metrics disclosure token on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0662`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("treats additional unicode decimal one metrics disclosure tokens as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0BE7`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u1041`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("drops unicode decimal-one metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0661&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats fullwidth FALSE metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\uFF26\uFF41\uFF4C\uFF53\uFF45`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("canonicalizes CJK-one open token to 1 when writing open state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u4E00&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });  it("treats fullwidth OFF metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\uFF2F\uFF26\uFF26`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("rejects khmer decimal two metrics disclosure token on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u17E2`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("drops Tamil decimal-one metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0BE7&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats fullwidth zero metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\uFF10`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("canonicalizes unicode-decimal-one open token to 1 when writing open state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0661&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats south-asian decimal one metrics disclosure tokens as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0AE7`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0D67`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0CE7`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("rejects Gujarati decimal two metrics disclosure token on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0AE8`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("drops Malayalam decimal-one metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0D67&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats lone fullwidth F metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\uFF26`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("canonicalizes Gujarati decimal-one open token to 1 when writing open state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0AE7&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats extended unicode decimal one metrics disclosure tokens as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0A67`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u1811`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\uABF1`).metricsSummaryOpen,
    ).toBe(true);
  });  it("canonicalizes roman-one open token to 1 when writing open state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u2160&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });

  it("rejects Gurmukhi decimal two metrics disclosure token on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0A68`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("drops Gurmukhi decimal-one metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0A67&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats lone fullwidth T metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\uFF34`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("canonicalizes Mongolian decimal-one open token to 1 when writing open state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u1811&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats minority-script unicode decimal one metrics disclosure tokens as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{11067}`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{11651}`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{11C51}`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{16B51}`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("rejects Kayah Li decimal two metrics disclosure token on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{11068}`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("drops Kayah Li decimal-one metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{11067}&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats lone fullwidth O metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\uFF2F`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("canonicalizes Pau Cin Hau decimal-one open token to 1 when writing open state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{16B51}&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats additional decimal-run digit one metrics disclosure tokens as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{A9F1}`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{1A81}`).metricsSummaryOpen,
    ).toBe(true);
  });  it("treats curly-brace one metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=%7B1%7D`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("treats fullwidth curly-brace one metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=%EF%BD%9B1%EF%BD%9D`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("treats doubled curly-brace one metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=%7B%7B1%7D%7D`).metricsSummaryOpen,
    ).toBe(false);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=%7B1%7D%E2%80%8B`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("treats true metrics disclosure token with a non-open ASCII letter inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=trque`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with an unlisted supplementary-plane sign inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{13460}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("rejects Myanmar Shan decimal two metrics disclosure token on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{11652}`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("rejects Pau Cin Hau decimal two metrics disclosure token on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{16B52}`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("drops Myanmar Shan decimal-one metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{11651}&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });

  it("canonicalizes Bhaiksuki decimal-one open token to 1 when writing open state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{11C51}&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });

  it("drops Bhaiksuki decimal-one metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{11C51}&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats lone fullwidth Y metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\uFF39`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("canonicalizes Kayah Li decimal-one open token to 1 when writing open state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u{11067}&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });  it("treats NFKC fullwidth YES metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\uFF59\uFF45\uFF53`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("drops enclosed-digit one metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u24F5&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });

  it("canonicalizes comma-decimal open token to 1 when writing open state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1,0&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });

  it("drops comma-decimal metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1,0&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });
  it("treats locale comma-decimal one metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1,0`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats comma-separated thousands-style token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1,000`).metricsSummaryOpen,
    ).toBe(false);
  });
  it("treats radix-prefixed one metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0b1`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0o1`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats radix-prefixed non-one metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0b10`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("treats invalid hex metrics disclosure tokens as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0x1`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0X1`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0x1.0`).metricsSummaryOpen,
    ).toBe(false);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0x1e0`).metricsSummaryOpen,
    ).toBe(false);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=00x1`).metricsSummaryOpen,
    ).toBe(false);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0x10`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("treats true metrics disclosure token with line separator inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tru\u2028e`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with paragraph separator inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\u2029n`).metricsSummaryOpen,
    ).toBe(true);
  });



  it("treats ON metrics disclosure token with ogham space inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\u1680n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with ideographic space inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=t\u3000rue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with braille blank inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\u2800n`).metricsSummaryOpen,
    ).toBe(true);
  });


  it("treats ON metrics disclosure token with braille dot pattern inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\u2801n`).metricsSummaryOpen,
    ).toBe(true);
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\u2802n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with thin space inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\u2009n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats yes metrics disclosure token with narrow no-break space inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=y\u202Fes`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with hair space inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=t\u200Arue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with zero-width joiner inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\u200Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth exclamation inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF01n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with dotted circle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25CCue`).metricsSummaryOpen,
    ).toBe(true);
  });


  it("treats ON metrics disclosure token with fullwidth question inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF1Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white circle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25CBue`).metricsSummaryOpen,
    ).toBe(true);
  });


  it("treats ON metrics disclosure token with fullwidth tilde inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF5En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with large circle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25EFue`).metricsSummaryOpen,
    ).toBe(true);
  });


  it("treats ON metrics disclosure token with fullwidth full stop inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF0En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with fisheye inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25C9ue`).metricsSummaryOpen,
    ).toBe(true);
  });


  it("treats ON metrics disclosure token with fullwidth comma inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF0Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with medium black circle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25CFue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("drops padded false metrics disclosure token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= false `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
  });

  it("uses the first metrics disclosure token when yes precedes no in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=yes&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=no`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });


  it("treats ON metrics disclosure token with fullwidth solidus inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF0Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with shadowed white circle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25CDue`).metricsSummaryOpen,
    ).toBe(true);
  });


  it("treats ON metrics disclosure token with fullwidth colon inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF1An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with bullseye inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25CEue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("drops padded yes metrics disclosure token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= yes `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
  });


  it("treats ON metrics disclosure token with fullwidth semicolon inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF1Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with circle upper-right quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25D1ue`).metricsSummaryOpen,
    ).toBe(true);
  });


  it("treats ON metrics disclosure token with fullwidth asterisk inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF0An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with circle lower-right quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25D2ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("drops padded no metrics disclosure token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= no `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
  });

  it("uses the first metrics disclosure token when FALSE precedes TRUE in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=FALSE&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=TRUE`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });


  it("treats ON metrics disclosure token with fullwidth plus inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF0Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with circle left-half black inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25D0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth ampersand inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF06n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with circle right-half black inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25D3ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth left parenthesis inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF08n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with circle upper half black inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25D4ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth right parenthesis inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF09n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with circle lower half black inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25D5ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth hyphen inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF0Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with circle lower left quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25D6ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth apostrophe inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF07n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with circle lower right quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25D7ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth quotation mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF02n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with circle upper right quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25D8ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth number sign inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF03n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with circle upper left quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25D9ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth dollar sign inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF04n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with circle lower right quadrant arc inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25DAue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth percent sign inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF05n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with circle upper right quadrant arc inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25DBue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("uses the first metrics disclosure token when yes precedes one in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=yes&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth digit zero inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF10n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with upper right quadrant circular arc inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25DCue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth digit one inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF11n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with lower left quadrant circular arc inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25DDue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with fullwidth digit two inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF12n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with lower right quadrant circular arc inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25DEue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("canonicalizes metrics open to 1 when writing open state from a padded TRUE base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= TRUE `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });


  it("treats ON metrics disclosure token with fullwidth digit three inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF13n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with upper left quadrant circular arc inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25DFue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth digit four inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF14n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with upper half circular arc inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25E0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("canonicalizes metrics open to 1 when writing open state from a padded ON base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= ON `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });

  it("uses the first metrics disclosure token when one precedes off in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth digit five inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF15n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with lower half circular arc inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25E1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("uses the first metrics disclosure token when yes precedes off in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=yes&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth digit six inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF16n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with circle with two dots inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25E2ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("uses the first metrics disclosure token when no precedes off in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=no&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("treats ON metrics disclosure token with fullwidth digit seven inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF17n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with circle with two dots above inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25E3ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("uses the first metrics disclosure token when false precedes off in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=false&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("treats ON metrics disclosure token with fullwidth digit eight inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF18n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black lower right triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25E4ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth digit nine inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF19n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black lower left triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25E5ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with fullwidth low line inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF3Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white large square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25EEue`).metricsSummaryOpen,
    ).toBe(true);
  });




  it("treats ON metrics disclosure token with halfwidth katakana letter ku inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF78n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white curved lower-right triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25BBue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ke inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF79n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black curved lower-right quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25BAue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ko inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black right-pointing small triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25B9ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter sa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white right-pointing small triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25B8ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter shi inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black right-pointing triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25B6ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter su inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white right-pointing triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25B5ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter se inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black left-pointing pointer triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25B4ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter so inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black up-pointing triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25B2ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ta inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF80n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white up-pointing triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25B3ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ti inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF81n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black left-pointing triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25B1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter tu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF82n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white left-pointing triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25B0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter te inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF83n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black vertical rectangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25AEue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter to inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF84n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white vertical rectangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25AFue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter na inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF85n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white small square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25A9ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ni inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF86n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black small square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25A7ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter nu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF87n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black medium square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25A6ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter ne inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF88n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white medium square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25A5ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter no inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF89n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with square with horizontal fill inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25A4ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter ha inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white square containing black small square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25A3ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter hi inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white square with rounded corners inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25A2ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter fu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25A1ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter he inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25A0ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter ho inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with light shade inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2591ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter ma inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with medium shade inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2592ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter mi inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF90n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with dark shade inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2593ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter mu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF91n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with upper half block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2594ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter me inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF92n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with lower half block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2595ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter mo inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF93n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with left half block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2596ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter yo inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF94n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with right half block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2597ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter ra inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF95n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with upper left quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2598ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter ri inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF96n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with upper right quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2599ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter ru inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF97n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with lower left quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u259Aue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter re inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF98n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with lower right quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u259Bue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter ro inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF99n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with full block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2588ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter wa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with lower one eighth block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2581ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter n inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with lower one quarter block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2582ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter vu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with lower three eighths block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2583ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter small a inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with lower five eighths block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2584ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana voiced sound mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with upper one eighth block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2585ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana semi-voiced sound mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with upper three eighths block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2586ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth ideographic full stop inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF61n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with lower seven eighths block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2587ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth left corner bracket inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF63n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light upper right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2580ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth right corner bracket inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF64n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down light and right heavy inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u258Fue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth ideographic comma inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF65n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up light and right heavy inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u258Eue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth ideographic centre dot inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF66n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light vertical inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u258Cue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth ideographic circle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF67n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy vertical inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u258Due`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth ideographic square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF68n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light diagonal upper right to lower left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u258Bue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth black circle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF69n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light diagonal upper left to lower right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u258Aue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth ideographic star inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light diagonal cross inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2589ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth circled ideographic star inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with light left half block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u259Cue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth rightward arrow inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with light up and heavy down inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u259Due`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth rightwards two dot leader inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with light up and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u259Eue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth rightwards double arrow inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with heavy up and heavy down inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u259Fue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth wave dash inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with square with vertical fill inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25A8ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth prolonged sound mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF70n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light down and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2590ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter small a inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF71n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light horizontal inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2500ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter i inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF72n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light vertical rule inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2502ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter u inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF73n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy horizontal inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2503ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter e inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF74n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy vertical rule inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2501ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter o inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF75n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light down inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2504ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ka inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF76n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy down rule inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2505ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ku inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF78n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light up and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2506ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ke inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF79n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy up and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2507ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ko inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light up and heavy right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2508ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter sa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy up and heavy right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2509ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter shi inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light up and heavy down inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u250Aue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter se inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy up and heavy down inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u250Bue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter so inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light up and light down inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u250Cue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ta inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy up and light down inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u250Due`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ti inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF80n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light down and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u250Eue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter tu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF81n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy down and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u250Fue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter te inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF82n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light vertical and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2510ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter to inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF83n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy vertical and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2511ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ni inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF86n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy vertical and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2512ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter nu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF87n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light vertical and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2513ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ne inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF88n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy down and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2514ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter no inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF89n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up heavy and right light inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2515ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ha inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light up and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2516ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter hi inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy up and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2517ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter fu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light up and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2518ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter he inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light down and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2519ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ho inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy left and light right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u251Aue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ma inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light left and light right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u251Bue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter mi inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF90n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light vertical and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u251Cue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter mu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF91n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy vertical and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u251Due`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter me inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF92n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light down and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u251Eue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter mo inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF93n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy down and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u251Fue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter yo inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF95n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy down and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2520ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ra inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF97n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light down and horizontal inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2521ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ri inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF98n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy down and horizontal inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2522ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ru inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF99n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light up and horizontal inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2523ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter re inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy up and horizontal inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2524ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ro inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light up and heavy down inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2525ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter wa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy up and heavy down inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2526ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter n inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light up and light down inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2527ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana voiced sound mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy up and light down inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2528ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana semi-voiced sound mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light down and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2529ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth ideographic full stop inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF61n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy down and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2530ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth left corner bracket inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF62n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light vertical and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2531ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth right corner bracket inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF63n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy vertical and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2532ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth ideographic comma inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF64n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light down and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2533ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth ideographic centre dot inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF65n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy down and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2534ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth ideographic circle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF66n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light up and light right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2535ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth ideographic square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF67n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy up and light right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2536ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth black circle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF68n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light vertical and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2537ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth ideographic star inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF69n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy vertical and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2538ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth circled ideographic star inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light up and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2539ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth rightward arrow inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy up and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2540ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth rightwards two dot leader inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light vertical and horizontal inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2541ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth rightwards double arrow inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy vertical and horizontal inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2542ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter small e inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light left and vertical inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2543ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter small o inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy left and vertical inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2544ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana prolonged sound mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF70n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light down and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2545ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter a inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF71n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy down and left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2546ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter i inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF72n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings light up and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2547ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter u inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF73n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings heavy up and right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2548ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter e inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF74n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down heavy and right light inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2549ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter o inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF75n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up light and right heavy inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u254Aue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ka inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF76n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down light and right heavy inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u254Bue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ku inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF78n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down heavy and right heavy inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u254Due`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ke inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF79n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up light and left heavy inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u254Eue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ko inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down light and left heavy inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u254Fue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter sa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings double horizontal inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2550ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter shi inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings double vertical inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2551ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter su inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down single and right double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2552ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter se inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down double and right single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2553ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter so inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF7Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down single and left double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2554ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ta inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF80n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down double and left single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2555ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ti inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF81n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up single and horizontal double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2556ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter tu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF82n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up double and horizontal single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2557ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter te inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF83n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down single and horizontal double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2558ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter to inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF84n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down double and horizontal single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2559ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter na inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF85n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings double vertical and horizontal inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u255Aue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ni inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF86n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down single and up double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u255Bue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter nu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF87n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down double and up single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u255Cue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ne inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF88n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up single and down double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u255Due`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter no inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF89n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up double and down single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u255Eue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ha inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings double vertical and single horizontal inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u255Fue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter hi inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings double horizontal and single vertical inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2560ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter fu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings double right and single left inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2561ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter he inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings double left and single right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2562ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ho inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings single horizontal and double vertical inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2563ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ma inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF8Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings single vertical and double horizontal inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2564ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter mi inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF90n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings double vertical and single horizontal inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2565ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter mu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF91n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings double horizontal and single vertical inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2566ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter me inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF92n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down double and left single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2567ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter mo inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF93n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down single and left double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2568ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ya inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF94n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down double and right single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2569ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter yu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF95n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down single and right double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u256Aue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter yo inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF96n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up double and left single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u256Bue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ra inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF97n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up single and right double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u256Cue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ri inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF98n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up single and left double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u256Due`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ru inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF99n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up double and right single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u256Eue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter re inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up single and right double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u256Fue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ro inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down double and horizontal single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2570ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter wa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down single and horizontal double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2571ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter n inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down double and horizontal single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2572ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana voiced sound mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up double and left single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2573ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana semi-voiced sound mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up single and left double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2574ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana prolonged sound mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF70n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up double and right single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2575ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter small a inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF67n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up single and right double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2576ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter small i inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF68n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down single and horizontal double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2577ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter small u inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF69n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings down double and horizontal single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2578ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter small e inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up single and left double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2579ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter small o inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up double and left single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u257Aue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter small ya inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up single and right heavy inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u257Bue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter small yu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up double and right heavy inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u257Cue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter small yo inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up single and right light inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u257Due`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter small tu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up double and horizontal single inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u257Eue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana prolonged sound mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF70n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up single and horizontal double inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u257Fue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana voiced sound mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings upper half block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2580ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana semi-voiced sound mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings lower one eighth block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2581ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter n inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings lower one quarter block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2582ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter wa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings lower three eighths block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2583ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ro inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings lower five eighths block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2584ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter re inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF9An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings lower seven eighths block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2585ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ru inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF99n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings upper seven eighths block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2586ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ri inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF98n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings upper five eighths block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2587ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ra inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF97n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings upper three eighths block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2588ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter yo inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF96n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings upper one eighth block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2589ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter yu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF95n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings upper one quarter block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u258Aue`).metricsSummaryOpen,
    ).toBe(true);
  });


  it("treats ON metrics disclosure token with halfwidth katakana letter ya inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF94n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings upper three eighths block inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u258Bue`).metricsSummaryOpen,
    ).toBe(true);
  });  it("treats true metrics disclosure token with box drawings U+252A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u252Aue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings U+252B inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u252Bue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings U+253A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u253Aue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings U+253B inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u253Bue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white right-pointing pointer inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25B7ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white down-pointing small triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25BFue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white circle with upper left quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25F4ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white circle with lower left quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25F5ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black sun with rays inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2600ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with cloud inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2601ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black scissors inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2702ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white heavy check mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2705ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with three dimensional angle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u27C0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white triangle containing small white triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u27C1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with upwards quadruple arrow inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u27F0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with downwards quadruple arrow inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u27F1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with rightwards two-headed arrow with vertical stroke inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2900ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with rightwards two-headed arrow with double vertical stroke inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2901ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with triple vertical bar delimiter inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2980ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with z notation spot inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2981ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with n-ary circled dot operator inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2A00ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with n-ary circled plus operator inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2A01ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats true metrics disclosure token with north east white arrow inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2B00ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with north west white arrow inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2B01ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats true metrics disclosure token with Glagolitic capital letter azu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2C00ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Glagolitic capital letter buky inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2C01ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats true metrics disclosure token with Latin capital letter L with double bar inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2C60ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Latin small letter L with double bar inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2C61ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats true metrics disclosure token with Coptic capital letter alfa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2C80ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Coptic small letter alfa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2C81ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats true metrics disclosure token with Georgian small letter an inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2D00ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Georgian small letter ban inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2D01ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats true metrics disclosure token with Tifinagh letter ya inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2D30ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Tifinagh letter yab inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2D31ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats true metrics disclosure token with Ethiopic syllable loa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2D80ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Ethiopic syllable moa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2D81ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats true metrics disclosure token with right angle substitution marker inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2E00ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with right angle dotted substitution marker inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2E01ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats true metrics disclosure token with CJK radical repeat inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2E80ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with CJK radical cliff inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2E81ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats true metrics disclosure token with Kangxi radical line inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2F01ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Kangxi radical dot inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2F02ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats Kangxi radical one metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u2F00`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats true metrics disclosure token with ideographic description character left to right inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2FF0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with ideographic description character above to below inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2FF1ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats true metrics disclosure token with ideographic comma inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3001ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with ideographic full stop inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3002ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats true metrics disclosure token with hiragana letter small a inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3041ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with hiragana letter a inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3042ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with katakana-hiragana double hyphen inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u30A0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with katakana letter small a inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u30A1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with bopomofo letter b inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3105ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with bopomofo letter p inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3106ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with hangul letter kiyeok inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3131ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with hangul letter ssangkiyeok inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3132ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with ideographic annotation linking mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3190ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with ideographic annotation reverse mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3191ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with bopomofo letter bu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u31A0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with bopomofo letter zi inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u31A1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with CJK stroke t inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u31C0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with CJK stroke wg inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u31C1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with katakana letter small ku inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u31F0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with katakana letter small si inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u31F1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with parenthesized hangul kiyeok inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3200ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with parenthesized hangul nieun inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3201ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats circled ideograph one metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u3280`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with square apaato inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3300ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with square aruhua inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3301ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with CJK extension A ideograph U+3400 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3400ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with CJK extension A ideograph U+3401 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3401ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Yijing hexagram for the creative heaven inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u4DC0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Yijing hexagram for the receptive earth inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u4DC1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with CJK unified ideograph U+4E01 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u4E01ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with CJK unified ideograph U+4E02 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u4E02ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Yi syllable it inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA000ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Yi syllable ix inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA001ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Yi radical qot inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA490ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Yi radical li inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA491ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Lisu letter ba inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA4D0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Lisu letter pa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA4D1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Vai syllable ee inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA500ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Vai syllable een inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA501ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cyrillic capital letter zemlya inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA640ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cyrillic small letter zemlya inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA641ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Bamum letter a inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA6A0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Bamum letter ka inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA6A1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with modifier letter Chinese tone yin ping inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA700ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with modifier letter Chinese tone yang ping inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA701ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with modifier letter stress and high tone inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA720ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with modifier letter stress and low tone inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA721ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Syloti Nagri letter a inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA800ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Syloti Nagri letter i inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA801ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with North Indic fraction one quarter inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA830ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with North Indic fraction one half inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA831ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Phags-pa letter ka inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA840ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Phags-pa letter kha inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA841ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Saurashtra letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA882ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Saurashtra letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA883ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Devanagari sign spacing candrabindu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA8F2ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Devanagari sign candrabindu virama inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA8F3ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Kayah Li digit zero inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA900ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Kayah Li digit one inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA901ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Rejang letter ka inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA930ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Rejang letter ga inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA931ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Hangul choseong tikeut-mieum inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA960ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Hangul choseong tikeut-pieup inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA961ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Javanese letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA984ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Javanese letter I Kawi inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA985ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Myanmar letter Shan gha inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA9E0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Myanmar letter Shan cha inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uA9E1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cham letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAA00ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cham letter I inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAA01ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Myanmar letter Khamti ga inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAA60ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Myanmar letter Khamti ca inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAA61ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Tai Viet letter low ko inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAA80ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Tai Viet letter high ko inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAA81ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Meetei Mayek letter E inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAAE0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Meetei Mayek letter O inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAAE1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Ethiopic syllable TTHU inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAB01ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Ethiopic syllable TTHI inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAB02ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Latin small letter barred alpha inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAB30ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Latin small letter a reversed-schwa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAB31ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cherokee small letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAB70ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cherokee small letter E inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAB71ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Meetei Mayek letter kok inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uABC0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Meetei Mayek letter sam inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uABC1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Hangul syllable GA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAC00ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Hangul syllable GAG inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uAC01ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Hangul jungseong O-yeo inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uD7B0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Hangul jungseong O-O-I inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uD7B1ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with private use character U+E000 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uE000ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with private use character U+E001 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uE001ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with CJK compatibility ideograph U+F900 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uF900ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with CJK compatibility ideograph U+F901 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uF901ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Latin small ligature ff inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFB00ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Latin small ligature fi inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFB01ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Arabic letter alef wasla isolated form inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFB50ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Arabic letter alef wasla final form inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFB51ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with presentation form for vertical comma inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFE10ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with presentation form for vertical ideographic comma inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFE11ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with presentation form for vertical two dot leader inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFE30ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with presentation form for vertical em dash inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFE31ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with small comma inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFE50ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with small ideographic comma inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFE51ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Arabic fathatan isolated form inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFE70ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Arabic tatweel with fathatan above inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFE71ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with fullwidth Latin capital letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFF21ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with fullwidth Latin capital letter B inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFF22ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with fullwidth Latin small letter a inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFF41ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with fullwidth Latin small letter b inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFF42ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with fullwidth right white parenthesis inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFF60ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with fullwidth cent sign inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\uFFE0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Linear B syllable B008 A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10000}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Linear B syllable B038 E inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10001}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Linear B ideogram B100 man inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10080}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Linear B ideogram B102 woman inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10081}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Aegean word separator line inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10100}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Aegean word separator dot inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10101}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Greek acrophonic Attic one quarter inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10140}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Greek acrophonic Attic one half inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10141}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Roman sextans sign inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10190}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Roman uncia sign inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10191}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Phaistos disc sign pedestrian inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{101D0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Phaistos disc sign plumed head inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{101D1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Lycian letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10280}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Lycian letter E inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10281}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Carian letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{102A0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Carian letter P2 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{102A1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Coptic epact digit one inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{102E1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Coptic epact digit two inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{102E2}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old Italic letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10300}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old Italic letter BE inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10301}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Gothic letter ahsa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10330}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Gothic letter bairkan inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10331}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old Permic letter AN inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10350}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old Permic letter BUR inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10351}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Ugaritic letter alpa inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10380}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Ugaritic letter beta inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10381}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old Persian sign A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{103A0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old Persian sign I inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{103A1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Deseret capital letter long I inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10400}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Deseret capital letter long E inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10401}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Shavian letter peep inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10450}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Shavian letter tot inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10451}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Osmanya letter alef inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10480}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Osmanya letter ba inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10481}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Osage capital letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{104B0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Osage capital letter AI inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{104B1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Elbasan letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10500}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Elbasan letter BE inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10501}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Caucasian Albanian letter ALT inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10530}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Caucasian Albanian letter BET inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10531}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Vithkuqi capital letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10570}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Vithkuqi capital letter BBE inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10571}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Todhri letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{105C0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Todhri letter AS inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{105C1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Linear A sign AB001 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10600}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Linear A sign AB002 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10601}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with modifier letter small capital AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10780}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with modifier letter superscript triangular colon inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10781}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cypriot syllable A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10800}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cypriot syllable E inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10801}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Imperial Aramaic letter aleph inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10840}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Imperial Aramaic letter beth inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10841}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Palmyrene letter aleph inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10860}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Palmyrene letter beth inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10861}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Nabataean letter final aleph inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10880}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Nabataean letter aleph inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10881}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Hatran letter aleph inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{108E0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Hatran letter beth inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{108E1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Phoenician letter alf inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10900}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Phoenician letter bet inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10901}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Lydian letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10920}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Lydian letter B inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10921}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Sidetic letter N01 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10940}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Sidetic letter N02 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10941}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Meroitic hieroglyphic letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10980}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Meroitic hieroglyphic letter E inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10981}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Meroitic cursive letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{109A0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Meroitic cursive letter E inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{109A1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Kharoshthi letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10A00}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Kharoshthi letter KA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10A10}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old South Arabian letter HE inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10A60}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old South Arabian letter LAMEDH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10A61}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old North Arabian letter HEH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10A80}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old North Arabian letter LAM inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10A81}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Manichaean letter aleph inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10AC0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Manichaean letter beth inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10AC1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Avestan letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10B00}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Avestan letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10B01}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Inscriptional Parthian letter ALEPH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10B40}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Inscriptional Parthian letter BETH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10B41}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Inscriptional Pahlavi letter ALEPH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10B60}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Inscriptional Pahlavi letter BETH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10B61}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Psalter Pahlavi letter ALEPH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10B80}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Psalter Pahlavi letter BETH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10B81}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old Turkic letter ORKHON A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10C00}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old Turkic letter YENISEI A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10C01}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old Hungarian capital letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10C80}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old Hungarian capital letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10C81}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Hanifi Rohingya letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10D00}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Hanifi Rohingya letter BA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10D01}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Garay digit ZERO inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10D40}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Garay digit ONE inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10D41}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Rumi digit ONE inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10E60}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Rumi digit TWO inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10E61}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Yezidi letter ELIF inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10E80}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Yezidi letter BE inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10E81}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

    it("treats true metrics disclosure token with Arabic letter DAL WITH TWO DOTS VERTICALLY BELOW inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10EC2}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Arabic letter TAH WITH TWO DOTS VERTICALLY BELOW inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10EC3}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old Sogdian letter ALEPH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10F00}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old Sogdian letter FINAL ALEPH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10F01}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Sogdian letter ALEPH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10F30}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Sogdian letter BETH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10F31}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old Uyghur letter ALEPH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10F70}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Old Uyghur letter BETH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10F71}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Chorasmian letter ALEPH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10FB0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Chorasmian letter SMALL ALEPH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10FB1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Elymaic letter ALEPH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10FE0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Elymaic letter BETH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{10FE1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Brahmi sign JIHVAMULIYA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11003}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Brahmi sign UPADHMANIYA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11004}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Kaithi letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11083}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Kaithi letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11084}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Sora Sompeng letter SAH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{110D0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Sora Sompeng letter TAH inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{110D1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Chakma letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11103}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Chakma letter I inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11104}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Mahajani letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11150}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Mahajani letter I inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11151}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Sharada letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11184}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Sharada letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11183}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Sinhala archaic digit two inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{111E2}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Sinhala archaic digit one inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{111E1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Khojki letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11201}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Khojki letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11200}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Multani letter I inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11281}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Multani letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11280}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Khudawadi letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{112B1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Khudawadi letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{112B0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Grantha letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11306}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Grantha letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11305}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Tulu-Tigalari letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11381}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Tulu-Tigalari letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11380}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Newa letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11401}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Newa letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11400}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Tirhuta anji inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11480}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Tirhuta letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11481}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Siddham letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11581}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Siddham letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11580}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Modi letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11601}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Modi letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11600}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Mongolian birga with ornament inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11660}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Mongolian rotated birga inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11661}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Takri letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11681}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Takri letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11680}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Myanmar Pao digit one inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{116D1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Myanmar Pao digit zero inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{116D0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Ahom letter KHA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11701}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Ahom letter KA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11700}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Dogra letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11801}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Dogra letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11800}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Warang Citi capital letter NGAA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{118A0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Warang Citi capital letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{118A1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Dives Akuru letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11901}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Dives Akuru letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11900}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Nandinagari letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{119A1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Nandinagari letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{119A0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Zanabazar Square letter KA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11A0B}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Zanabazar Square letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11A00}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Soyombo letter KA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11A5C}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Soyombo letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11A50}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Canadian syllabics Nattilik HII inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11AB1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Canadian syllabics Nattilik HI inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11AB0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Pau Cin Hau letter KA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11AC1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Pau Cin Hau letter PA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11AC0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Devanagari head mark with headstroke inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11B01}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Devanagari head mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11B00}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Sunuwar letter TASLA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11BC1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Sunuwar letter DEVI inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11BC0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Bhaiksuki letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11C01}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Bhaiksuki letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11C00}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Marchen mark shad inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11C71}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Marchen head mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11C70}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Masaram Gondi letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11D01}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Masaram Gondi letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11D00}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Gunjala Gondi letter AA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11D61}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Gunjala Gondi letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11D60}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Tolong Siki letter E inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11DB1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Tolong Siki letter I inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11DB0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Makasar letter GA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11EE1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Makasar letter KA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11EE0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Kawi sign repha inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11F02}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Kawi letter A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11F04}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Lisu letter YHA inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11FB0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Lisu Supplement unassigned scalar inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11FB1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Tamil fraction one three-hundred-and-twentieth inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11FC0}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Tamil fraction one one-hundred-and-sixtieth inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{11FC1}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cuneiform sign A times A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{12001}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cuneiform sign A inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{12000}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cuneiform numeric sign three ash inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{12401}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cuneiform numeric sign two ash inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{12400}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cuneiform sign AB times NUN tenu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{12480}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cuneiform sign AB times SHU2 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{12481}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cypro-Minoan sign CM001 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{12F90}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Cypro-Minoan sign CM002 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{12F91}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Egyptian hieroglyph A001 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{13000}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Egyptian hieroglyph A002 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{13001}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Egyptian hieroglyph full blank inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{13441}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Egyptian hieroglyph half blank inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{13442}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Egyptian hieroglyph-13460 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{13460}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with Egyptian hieroglyph-13461 inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u{13461}ue`).metricsSummaryOpen,
    ).toBe(true);
  });

it("treats ON metrics disclosure token with halfwidth katakana letter ki inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF77n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with box drawings up heavy and right light inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u254Cue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with halfwidth katakana letter ki inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF77n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black curved upper-right quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25BCue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter ka inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF76n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white curved lower-right quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25BDue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter o inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF75n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white curved lower-left quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25BEue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter e inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF74n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white curved upper-right quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25C0ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter u inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF73n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white curved upper-left quadrant inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25C1ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter i inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF72n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black curved lower-left triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25C2ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter a inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF71n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white lower-right triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25C5ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana prolonged sound mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF70n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black lower-right triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25C4ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter small yo inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black lower-left triangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25C3ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter small yu inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6En`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth katakana letter small ya inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with lozenge inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25CAue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth ideographic ring inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white diamond containing black small diamond inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25C8ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth ideographic open bracket inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white diamond inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25C7ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth ideographic close bracket inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF6An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black diamond inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25C6ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth ideographic semicolon inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF69n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white rectangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25ADue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth ideographic exclamation mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF68n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black rectangle scalar inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25ACue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth ideographic question mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF67n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white small square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25ABue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth ideographic colon inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF66n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black small square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25AAue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth ideographic full stop inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF65n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with medium white circle with black dot inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25FFue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with halfwidth ideographic comma inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF64n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white medium small square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25FBue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with fullwidth right corner bracket inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF63n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white medium square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25FDue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with fullwidth left corner bracket inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF62n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black medium square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25FCue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with fullwidth macron inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF5Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black medium vertical rectangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25FEue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with fullwidth vertical line inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF5Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white square containing black very small square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25F3ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with fullwidth right curly bracket inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF5Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white square containing black large square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25F2ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with fullwidth left curly bracket inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF5Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white square containing black medium square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25F1ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with fullwidth grave accent inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF40n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white square containing black small square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25F0ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("uses the first metrics disclosure token when false precedes one in the query string for duplicate params", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=false&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });
  it("treats ON metrics disclosure token with fullwidth circumflex accent inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF3En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white vertical rectangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25EDue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("uses the first metrics disclosure token when OFF precedes zero in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=OFF&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });
  it("treats ON metrics disclosure token with fullwidth reverse solidus inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF3Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black rectangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25ECue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("clears stale fromSnapshot when clearing path selection with open metrics", () => {
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}&${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM)).toBeNull();
  });
  it("clears stale toSnapshot when clearing path selection with open metrics", () => {
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}&${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM)).toBeNull();
  });
  it("treats ON metrics disclosure token with fullwidth right square bracket inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF3Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black vertical rectangle inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25EBue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with fullwidth left square bracket inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF3Bn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with white small square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25EAue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("uses the first metrics disclosure token when false precedes on in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=false&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=on`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });
  it("treats ON metrics disclosure token with fullwidth commercial at inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF20n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black small square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25E9ue`).metricsSummaryOpen,
    ).toBe(true);
  });


  it("uses the first metrics disclosure token when TRUE precedes 0 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=TRUE&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });  it("uses the first metrics disclosure token when TRUE precedes off in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=TRUE&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with ideographic full stop inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF1En`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black medium small square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25E8ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("uses the first metrics disclosure token when yes precedes on in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=yes&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=on`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with fullwidth greater-than sign inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF1Dn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black medium square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25E7ue`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats ON metrics disclosure token with fullwidth less-than sign inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFF1Cn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with black large square inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u25E6ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("canonicalizes metrics open to 1 when writing open state from a padded FALSE base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= FALSE `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });

  it("uses the first metrics disclosure token when OFF precedes on in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=OFF&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=on`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });



  it("uses the first metrics disclosure token when YES precedes 0 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=YES&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });  it("uses the first metrics disclosure token when OFF precedes 1 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=OFF&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });
  it("uses the first metrics disclosure token when OFF precedes 0 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=OFF&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });  it("uses the first metrics disclosure token when FALSE precedes 1 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=FALSE&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });
  it("uses the first metrics disclosure token when FALSE precedes 0 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=FALSE&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });  it("uses the first metrics disclosure token when FALSE precedes off in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=FALSE&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });
  it("uses the first metrics disclosure token when YES precedes off in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=YES&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });

  it("drops padded ON metrics disclosure token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= ON `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
  });

  it("uses the first metrics disclosure token when zero precedes off in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });










  it("uses the first metrics disclosure token when false precedes 1 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=false&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });
  it("uses the first metrics disclosure token when false precedes 0 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=false&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });  it("uses the first metrics disclosure token when NO precedes 0 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=NO&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });
  it("uses the first metrics disclosure token when NO precedes 1 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=NO&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });  it("uses the first metrics disclosure token when ON precedes 0 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=ON&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });
  it("uses the first metrics disclosure token when ON precedes 1 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=ON&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });
  it("uses the first metrics disclosure token when on precedes 0 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=on&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });  it("uses the first metrics disclosure token when off precedes 1 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });
  it("uses the first metrics disclosure token when off precedes 0 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });  it("uses the first metrics disclosure token when no precedes 1 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=no&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });
  it("uses the first metrics disclosure token when no precedes 0 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=no&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });  it("uses the first metrics disclosure token when 1 precedes 0 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });  it("uses the first metrics disclosure token when 0 precedes 1 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });  it("uses the first metrics disclosure token when NO precedes on in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=NO&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=on`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });  it("uses the first metrics disclosure token when no precedes ON in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=no&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=ON`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });  it("uses the first metrics disclosure token when no precedes on in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=no&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=on`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("uses the first metrics disclosure token when ON precedes off in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=ON&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });

  it("uses the first metrics disclosure token when OFF precedes one in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=OFF&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("uses the first metrics disclosure token when ON precedes zero in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=ON&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });

  it("preserves snapshot ids when clearing finding selection with open metrics", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: fromId,
        toSnapshotId: toId,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}&${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}&${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM)).toBe(fromId);
    expect(params.get(REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM)).toBe(toId);
  });

  it("uses the first metrics disclosure token when no precedes one in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=no&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("clears stale path id when clearing finding selection with open metrics", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBeNull();
  });


  it("uses the first metrics disclosure token when yes precedes 0 in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=yes&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });  it("uses the first metrics disclosure token when yes precedes zero in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=yes&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });

  it("drops padded FALSE metrics disclosure token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= FALSE `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
  });

  it("uses the first metrics disclosure token when off precedes one in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("drops padded TRUE metrics disclosure token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= TRUE `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
  });

  it("uses the first metrics disclosure token when zero precedes one in the query string for duplicate params", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("preserves path id when clearing finding selection with open metrics", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: pathId,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBe(pathId);
  });

  it("drops padded YES metrics disclosure token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= YES `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
  });

  it("uses the first metrics disclosure token when one precedes zero in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });

  it("preserves finding id when clearing path selection with open metrics", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: findingId,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBe(findingId);
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBeNull();
  });

  it("drops padded NO metrics disclosure token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= NO `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
  });

  it("uses the first metrics disclosure token when zero precedes on in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=on`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("uses the first metrics disclosure token when on precedes zero in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=on&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });

  it("preserves snapshot ids when clearing path selection with open metrics", () => {
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: fromId,
        toSnapshotId: toId,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}&${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}&${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM)).toBe(fromId);
    expect(params.get(REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM)).toBe(toId);
  });

  it("clears stale snapshot ids when clearing finding selection with open metrics", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}&${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}&${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM)).toBeNull();
  });
  it("preserves open metrics when clearing finding selection only", () => {
    const findingId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
  });

  it("preserves foreign params when clearing finding selection only", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: pathId,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      [
        `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
        `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
        `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
        "foreign=keep",
      ].join("&"),
    );

    expect(params.get("foreign")).toBe("keep");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBe(pathId);
    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });  it("canonicalizes metrics open to 1 when writing open state from a padded off base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= off `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });

  it("uses the first metrics disclosure token when TRUE precedes FALSE in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=TRUE&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=FALSE`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });

  it("clears stale finding id when clearing path selection with open metrics", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBeNull();
  });



  it("preserves open metrics when clearing finding and path only", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: fromId,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      [
        `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
        `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
        `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
        `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
      ].join("&"),
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM)).toBe(fromId);
    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBeNull();
  });  it("preserves open metrics when clearing from and to snapshots only", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: findingId,
        selectedPathId: pathId,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      [
        `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
        `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
        `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
        `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
        `${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
      ].join("&"),
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBe(findingId);
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBe(pathId);
    expect(params.get(REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM)).toBeNull();

  });

  it("preserves foreign params when clearing from and to snapshots only", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: findingId,
        selectedPathId: pathId,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      [
        `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
        `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
        `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
        `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
        `${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
        "foreign=keep",
      ].join("&"),
    );

    expect(params.get("foreign")).toBe("keep");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBe(findingId);
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBe(pathId);
    expect(params.get(REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });  it("preserves open metrics when clearing snapshot selection only", () => {
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}&${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM)).toBeNull();
  });  it("preserves open metrics when clearing path selection only", () => {
    const pathId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBeNull();
  });
  it("preserves foreign params when clearing path selection only", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: findingId,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      [
        `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
        `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
        `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
        "foreign=keep",
      ].join("&"),
    );

    expect(params.get("foreign")).toBe("keep");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBe(findingId);
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });

  it("uses the first metrics disclosure token when true precedes false in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=true&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=false`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });  it("uses the first metrics disclosure token when false precedes true in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=false&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=true`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("remediationFactoryHrefFromSearch preserves metrics, selectedFinding, and selectedPath on pathname-only href", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const href = remediationFactoryHrefFromSearch(
      "/governance/remediation-factory",
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
    );

    expect(href).toBe(
      `/governance/remediation-factory?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
    );
  });
  it("canonicalizes metrics open to 1 when writing open state from a padded true base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= true `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });

  it("uses the first metrics disclosure token when no precedes yes in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=no&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=yes`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("remediationFactoryHrefFromSearch preserves metrics and selectedPath on pathname-only href", () => {
    const pathId = "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee";
    const href = remediationFactoryHrefFromSearch(
      "/governance/remediation-factory",
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
    );

    expect(href).toBe(
      `/governance/remediation-factory?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
    );
  });
  it("remediationFactoryHrefFromSearch preserves metrics and selectedFinding on pathname-only href", () => {
    const findingId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const href = remediationFactoryHrefFromSearch(
      "/governance/remediation-factory",
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
    );

    expect(href).toBe(
      `/governance/remediation-factory?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
    );
  });

  it("canonicalizes metrics open to 1 when writing open state from a padded YES base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= YES `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });  it("canonicalizes metrics open to 1 when writing open state from a padded on base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= on `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });

  it("preserves open metrics when writing a finding-only selection change", () => {
    const priorFinding = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const nextFinding = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: nextFinding,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${priorFinding}`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBe(nextFinding);
  });
  it("remediationFactoryHrefFromSearch preserves selectedPath on pathname-only href", () => {
    const pathId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const href = remediationFactoryHrefFromSearch(
      "/governance/remediation-factory",
      `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
    );

    expect(href).toBe(`/governance/remediation-factory?${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`);
  });
  it("preserves open metrics when writing a path-only selection change", () => {
    const priorPath = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const nextPath = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: nextPath,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${priorPath}`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBe(nextPath);
  });

  it("drops padded zero metrics disclosure token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= 0 `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
  });

  it("uses the first metrics disclosure token when zero precedes one in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("clears stale snapshot ids when writing closed metrics state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=cccccccc-cccc-cccc-cccc-cccccccccccc&${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=dddddddd-dddd-dddd-dddd-dddddddddddd&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
    );

    expect(params.get(REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
  });
  it("treats ON metrics disclosure token with halfwidth Hangul letter inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\uFFA1n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with vertical two-dot leader inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u3035ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("canonicalizes metrics open to 1 when writing open state from a padded false base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= false `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });

  it("uses the first metrics disclosure token when no precedes YES in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=no&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=YES`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("clears stale path selection when writing closed metrics state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
    );

    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
  });
  it("treats yes metrics disclosure token with middle dot inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=y\u00B7es`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with katakana middle dot inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\u30FBn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats yes metrics disclosure token with Devanagari vowel sign inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=y\u093Fes`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with medium mathematical space inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\u205Fn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("drops padded true metrics disclosure token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= true `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
  });

  it("uses the first metrics disclosure token when YES precedes no in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=YES&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=no`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });

  it("clears stale finding selection when writing closed metrics state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
    );

    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
  });
  it("treats ON metrics disclosure token with Oriya vowel sign inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\u0B0An`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with three-per-em space inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u2004ue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("canonicalizes metrics open to 1 when writing open state from a padded no base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= no `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });

  it("uses the first metrics disclosure token when off precedes on in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=on`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });
  it("treats true metrics disclosure token with ideographic half-fill space inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tr\u303Fue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with soft hyphen inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\u00ADn`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats yes metrics disclosure token with word joiner inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=y\u2060es`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with en quad space inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\u2000n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("drops padded OFF metrics disclosure token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= OFF `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
  });


  it("uses the first metrics disclosure token when OFF precedes false in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=OFF&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=false`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });  it("uses the first metrics disclosure token when on precedes off in the query string", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=on&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });
  it("canonicalizes metrics open to 1 when writing open state from a padded OFF base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= OFF `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });
  it("canonicalizes metrics open to 1 when writing open state from a padded NO base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}= NO `,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });
  it("canonicalizes metrics open to 1 when writing open state from a NO base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=NO`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });
  it("treats yes metrics disclosure token with Hangul filler inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=y\u3164es`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats ON metrics disclosure token with NBSP inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\u00a0n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats BOM-only metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\uFEFF`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("canonicalizes metrics open to 1 when writing open state from an off base", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=off`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });
  it("treats yes metrics disclosure token with horizontal tab inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=y\u0009es`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats NUL-only metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u0000`).metricsSummaryOpen,
    ).toBe(false);
  });
  it("treats true metrics disclosure token with vertical tab inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tru\u000Be`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats figure-space-only metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u2007`).metricsSummaryOpen,
    ).toBe(false);
  });
  it("treats ON metrics disclosure token with figure space inside as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=o\u2007n`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats true metrics disclosure token with combining mark inside the word as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=tru\u0301e`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("drops literal zero metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats empty metrics disclosure param as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=`).metricsSummaryOpen,
    ).toBe(false);
  });
  it("treats metrics disclosure token with combining acute after one as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1\u0301`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats disclosure true token with interstitial zero-width space as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=t\u200Brue`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats zero-width-space-only metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=\u200B`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("uses first toSnapshot param when duplicate values appear in search", () => {
    const first = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const second = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const state = parseRemediationFactoryUrlStateFromSearch(
      `?${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${first}&${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${second}`,
    );

    expect(state.toSnapshotId).toBe(first);
  });

  it("remediationFactoryHrefFromSearch preserves metrics and selectedFinding on pathname-only href when clearing path", () => {
    const findingId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const href = remediationFactoryHrefFromSearch(
      "/governance/remediation-factory",
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
    );

    expect(href).toContain(`${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`);
    expect(href).toContain(`${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`);
  });
  it("remediationFactoryHrefFromSearch preserves selectedFinding on pathname-only href when clearing path", () => {
    const findingId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const href = remediationFactoryHrefFromSearch(
      "/governance/remediation-factory",
      `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
    );

    expect(href).toContain(`${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`);
  });
  it("remediationFactoryHrefFromSearch preserves selectedFinding on pathname-only href", () => {
    const findingId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const href = remediationFactoryHrefFromSearch(
      "/governance/remediation-factory",
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
    );

    expect(href).toBe(`/governance/remediation-factory?${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`);
  });
  it("treats metrics disclosure token with zero-width space after one as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1\u200B`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("canonicalizes metrics open token with zero-width space after one to 1 when writing open state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1\u200B&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });
  it("treats uppercase ON metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=ON`).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats trailing-dot one metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1.`).metricsSummaryOpen,
    ).toBe(true);
  });

  it("treats trailing-dot non-one metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=2.`).metricsSummaryOpen,
    ).toBe(false);
  });
  it("treats scientific-notation non-one metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=2e0`).metricsSummaryOpen,
    ).toBe(false);
  });

  it("drops padded true metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=  true  &foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });
  it("treats mixed-case YES metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=YeS`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });

  it("canonicalizes padded yes metrics token to 1 when writing open state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=  yes  &foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get("foreign")).toBe("keep");
  });
  it("treats yes and on metrics disclosure tokens as open on read", () => {
    expect(parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=yes`).metricsSummaryOpen).toBe(true);
    expect(parseRemediationFactoryUrlStateFromSearch(`?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=on`).metricsSummaryOpen).toBe(true);
  });

  it("drops stale metrics disclosure param when toggling closed", () => {
    const params = remediationFactoryUrlStateToSearchParams({ selectedFindingId: null, selectedPathId: null, fromSnapshotId: null, toSnapshotId: null, metricsSummaryOpen: false }, `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&foreign=keep`);
    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats padded TRUE metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=  TRUE  `,
      ).metricsSummaryOpen,
    ).toBe(true);
  });
  it("treats OFF metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=OFF`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("treats zero metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("writes metrics disclosure open when all selection params are cleared", () => {
    const params = remediationFactoryUrlStateToSearchParams({
      selectedFindingId: null,
      selectedPathId: null,
      fromSnapshotId: null,
      toSnapshotId: null,
      metricsSummaryOpen: true,
    });

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
  });

  it("clears stale selection UUIDs when opening metrics from a populated base search", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
    );

    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });

  it("remediationFactoryHrefFromSearch preserves foreign query params without mutating selection", () => {
    const href = remediationFactoryHrefFromSearch(
      "/governance/remediation-factory",
      "selectedFinding=aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa&foreign=keep",
    );

    expect(href).toContain("selectedFinding=aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    expect(href).toContain("foreign=keep");
  });

  it("remediationFactoryHrefFromSearch threads pathname when search is empty", () => {
    expect(remediationFactoryHrefFromSearch("/governance/remediation-factory", "")).toBe(
      "/governance/remediation-factory",
    );
  });
  it("treats mixed-case false metrics disclosure token as closed on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=FaLsE`,
      ).metricsSummaryOpen,
    ).toBe(false);
  });

  it("drops tab-only finding id instead of writing blank param", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: "		",
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=stale`,
    );

    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
  });


  it("preserves foreign params when clearing all remediation selection params", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      [
        `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
        `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
        `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
        `${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
        "foreign=keep",
      ].join("&"),
    );

    expect(params.get(REMEDIATION_FACTORY_SELECTED_FINDING_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_SELECTED_PATH_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });  it("preserves foreign params when clearing snapshot selection", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=cccccccc-cccc-cccc-cccc-cccccccccccc&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });
  it("uses the first metrics disclosure token when the query string repeats the param", () => {
    const openFirst = parseRemediationFactoryUrlStateFromSearch(
      `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0`,
    );
    const closedFirst = parseRemediationFactoryUrlStateFromSearch(
      `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0&${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
    );

    expect(openFirst.metricsSummaryOpen).toBe(true);
    expect(closedFirst.metricsSummaryOpen).toBe(false);
  });

  it("drops padded on metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=  on  &foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });
  it("drops yes metrics token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=yes&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });
  it("uses the first selectedFinding token when the query string repeats the param", () => {
    const firstId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const secondId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const parsed = parseRemediationFactoryUrlStateFromSearch(
      `?${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${firstId}&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${secondId}`,
    );

    expect(parsed.selectedFindingId).toBe(firstId);
  });

  it("writes metrics open as 1 when base search used a legacy yes token", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=yes`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });
  it("uses the first selectedPath token when the query string repeats the param", () => {
    const firstId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const secondId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const parsed = parseRemediationFactoryUrlStateFromSearch(
      `?${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${firstId}&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${secondId}`,
    );

    expect(parsed.selectedPathId).toBe(firstId);
  });

  it("writes metrics open as 1 when base search used a legacy on token", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=on`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });
  it("uses the first fromSnapshot token when the query string repeats the param", () => {
    const firstId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const secondId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const parsed = parseRemediationFactoryUrlStateFromSearch(
      `?${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${firstId}&${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${secondId}`,
    );

    expect(parsed.fromSnapshotId).toBe(firstId);
  });

  it("writes metrics open as 1 when base search used a legacy true token", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=true`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBe("1");
  });








  it("remediationFactoryHrefFromSearch preserves metrics when clearing snapshots on pathname-only href", () => {
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const baseSearch = [
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
      `${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
    ].join("&");
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      baseSearch,
    );
    const href = remediationFactoryHrefFromSearch("/governance/remediation-factory", params.toString());

    expect(href).toBe(`/governance/remediation-factory?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`);
  });  it("remediationFactoryHrefFromSearch preserves foreign params when clearing snapshots on pathname-only href", () => {
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const baseSearch = [
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
      `${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
      "foreign=keep",
    ].join("&");
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      baseSearch,
    );
    const href = remediationFactoryHrefFromSearch("/governance/remediation-factory", params.toString());

    expect(href).toContain("foreign=keep");
    expect(href).toContain(`${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=`);
  });  it("remediationFactoryHrefFromSearch preserves snapshots when clearing metrics on pathname-only href", () => {
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const baseSearch = [
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
      `${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
    ].join("&");
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: fromId,
        toSnapshotId: toId,
        metricsSummaryOpen: false,
      },
      baseSearch,
    );
    const href = remediationFactoryHrefFromSearch("/governance/remediation-factory", params.toString());

    expect(href).toContain(`${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`);
    expect(href).toContain(`${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=`);
  });  it("remediationFactoryHrefFromSearch preserves foreign params when clearing metrics on pathname-only href", () => {
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const baseSearch = [
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
      `${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
      "foreign=keep",
    ].join("&");
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: fromId,
        toSnapshotId: toId,
        metricsSummaryOpen: false,
      },
      baseSearch,
    );
    const href = remediationFactoryHrefFromSearch("/governance/remediation-factory", params.toString());

    expect(href).toContain("foreign=keep");
    expect(href).toContain(`${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`);
    expect(href).toContain(`${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=`);
  });  it("remediationFactoryHrefFromSearch preserves snapshots when clearing finding and path on pathname-only href", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const baseSearch = [
      `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
      `${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
      `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
    ].join("&");
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: fromId,
        toSnapshotId: toId,
        metricsSummaryOpen: false,
      },
      baseSearch,
    );
    const href = remediationFactoryHrefFromSearch("/governance/remediation-factory", params.toString());

    expect(href).toContain(`${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`);
    expect(href).toContain(`${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=`);
  });  it("remediationFactoryHrefFromSearch preserves foreign params when clearing path and finding on pathname-only href", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const baseSearch = [
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
      `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
      "foreign=keep",
    ].join("&");
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      baseSearch,
    );
    const href = remediationFactoryHrefFromSearch("/governance/remediation-factory", params.toString());

    expect(href).toContain("foreign=keep");
    expect(href).toContain(`${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=`);
  });  it("remediationFactoryHrefFromSearch preserves open metrics when clearing path and finding on pathname-only href", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const baseSearch = [
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
      `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
    ].join("&");
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      baseSearch,
    );
    const href = remediationFactoryHrefFromSearch("/governance/remediation-factory", params.toString());

    expect(href).toBe(`/governance/remediation-factory?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`);
  });  it("remediationFactoryHrefFromSearch preserves snapshots when clearing path selection on pathname-only href", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const baseSearch = [
      `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
      `${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
      `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
    ].join("&");
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: findingId,
        selectedPathId: null,
        fromSnapshotId: fromId,
        toSnapshotId: toId,
        metricsSummaryOpen: false,
      },
      baseSearch,
    );
    const href = remediationFactoryHrefFromSearch("/governance/remediation-factory", params.toString());

    expect(href).toContain(`${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`);
    expect(href).toContain(`${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`);
    expect(href).toContain(`${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=`);
  });  it("remediationFactoryHrefFromSearch preserves foreign params when clearing path selection on pathname-only href", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const baseSearch = [
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
      `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
      "foreign=keep",
    ].join("&");
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: findingId,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      baseSearch,
    );
    const href = remediationFactoryHrefFromSearch("/governance/remediation-factory", params.toString());

    expect(href).toContain("foreign=keep");
    expect(href).toContain(`${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=`);
  });  it("remediationFactoryHrefFromSearch preserves snapshots when clearing finding selection on pathname-only href", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const baseSearch = [
      `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
      `${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
      `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
    ].join("&");
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: pathId,
        fromSnapshotId: fromId,
        toSnapshotId: toId,
        metricsSummaryOpen: false,
      },
      baseSearch,
    );
    const href = remediationFactoryHrefFromSearch("/governance/remediation-factory", params.toString());

    expect(href).toContain(`${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`);
    expect(href).toContain(`${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`);
    expect(href).toContain(`${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=`);
  });  it("remediationFactoryHrefFromSearch preserves foreign params when clearing finding selection on pathname-only href", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const baseSearch = [
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
      `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
      "foreign=keep",
    ].join("&");
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: pathId,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      baseSearch,
    );
    const href = remediationFactoryHrefFromSearch("/governance/remediation-factory", params.toString());

    expect(href).toContain("foreign=keep");
    expect(href).toContain(`${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=`);
  });  it("remediationFactoryHrefFromSearch preserves foreign params when clearing all selection on pathname-only href", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const baseSearch = [
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
      `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
      `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
      `${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
      "foreign=keep",
    ].join("&");
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      baseSearch,
    );
    const href = remediationFactoryHrefFromSearch("/governance/remediation-factory", params.toString());

    expect(href).toContain("foreign=keep");
    expect(href).toContain(`${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=`);
    expect(href).not.toContain(`${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=`);
  });  it("remediationFactoryHrefFromSearch preserves open metrics when clearing all selection params on pathname-only href", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const baseSearch = [
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`,
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}`,
      `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}`,
      `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
      `${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
    ].join("&");
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: true,
      },
      baseSearch,
    );
    const href = remediationFactoryHrefFromSearch("/governance/remediation-factory", params.toString());

    expect(href).toBe(`/governance/remediation-factory?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`);
  });  it("remediationFactoryHrefFromSearch preserves an open metrics disclosure param", () => {
    const href = remediationFactoryHrefFromSearch(
      "/governance/remediation-factory",
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1&foreign=keep`,
    );

    expect(href).toContain(`${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=1`);
    expect(href).toContain("foreign=keep");
  });
  it("uses the first toSnapshot token when the query string repeats the param", () => {
    const firstId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const secondId = "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee";
    const parsed = parseRemediationFactoryUrlStateFromSearch(
      `?${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${firstId}&${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${secondId}`,
    );

    expect(parsed.toSnapshotId).toBe(firstId);
  });

  it("treats a padded numeric one metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=%201%20`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });

  it("drops stale toSnapshot when clearing from snapshot from base search", () => {
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=cccccccc-cccc-cccc-cccc-cccccccccccc&${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
    );

    expect(params.get(REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM)).toBeNull();
    expect(params.get(REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM)).toBeNull();
  });
  it("drops zero metrics disclosure token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=0&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });

  it("remediationFactoryHrefFromSearch preserves fromSnapshot and toSnapshot on pathname-only href when clearing finding", () => {
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const href = remediationFactoryHrefFromSearch(
      "/governance/remediation-factory",
      `${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingId}&${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}&${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
    );

    expect(href).toContain(`${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`);
    expect(href).toContain(`${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`);
  });
  it("remediationFactoryHrefFromSearch preserves a fromSnapshot query param", () => {
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const href = remediationFactoryHrefFromSearch(
      "/governance/remediation-factory",
      `${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
    );

    expect(href).toContain(`${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`);
  });

  it("reads first-wins selection params independently for finding and path", () => {
    const findingFirst = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const findingSecond = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const pathFirst = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const pathSecond = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const parsed = parseRemediationFactoryUrlStateFromSearch(
      `?${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingFirst}&${REMEDIATION_FACTORY_SELECTED_FINDING_PARAM}=${findingSecond}&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathFirst}&${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathSecond}`,
    );

    expect(parsed.selectedFindingId).toBe(findingFirst);
    expect(parsed.selectedPathId).toBe(pathFirst);
  });
  it("drops false metrics disclosure token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=false&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });

  it("treats a padded true metrics disclosure token as open on read", () => {
    expect(
      parseRemediationFactoryUrlStateFromSearch(
        `?${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=%20true%20`,
      ).metricsSummaryOpen,
    ).toBe(true);
  });


  it("remediationFactoryHrefFromSearch preserves a fromSnapshot query param on pathname-only href when clearing path", () => {
    const fromId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const href = remediationFactoryHrefFromSearch(
      "/governance/remediation-factory",
      `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}&${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`,
    );

    expect(href).toContain(`${REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM}=${fromId}`);
  });  it("remediationFactoryHrefFromSearch preserves a toSnapshot query param on pathname-only href when clearing path", () => {
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const pathId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const href = remediationFactoryHrefFromSearch(
      "/governance/remediation-factory",
      `${REMEDIATION_FACTORY_SELECTED_PATH_PARAM}=${pathId}&${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
    );

    expect(href).toContain(`${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`);
  });
  it("remediationFactoryHrefFromSearch preserves a toSnapshot query param", () => {
    const toId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    const href = remediationFactoryHrefFromSearch(
      "/governance/remediation-factory",
      `${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`,
    );

    expect(href).toContain(`${REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM}=${toId}`);
  });

  it("drops NO metrics disclosure token from base search when writing closed state", () => {
    const params = remediationFactoryUrlStateToSearchParams(
      {
        selectedFindingId: null,
        selectedPathId: null,
        fromSnapshotId: null,
        toSnapshotId: null,
        metricsSummaryOpen: false,
      },
      `${REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM}=NO&foreign=keep`,
    );

    expect(params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM)).toBeNull();
    expect(params.get("foreign")).toBe("keep");
  });
});
