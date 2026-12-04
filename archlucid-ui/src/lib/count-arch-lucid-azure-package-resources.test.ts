import { strToU8, zipSync } from "fflate";
import { describe, expect, it } from "vitest";

import { countArchLucidAzurePackageResourcesFromFile } from "@/lib/count-arch-lucid-azure-package-resources";

function packageFile(resources: readonly unknown[]): File {
  const bytes = zipSync({ "resources.json": strToU8(JSON.stringify(resources)) });

  return new File([new Uint8Array(bytes)], "inventory.zip");
}

describe("countArchLucidAzurePackageResourcesFromFile", () => {
  it("returns no count if the package cannot be read locally", async () => {
    const file = packageFile([{ id: "resource-1" }]);
    file.arrayBuffer = async () => {
      throw new DOMException("The package is no longer readable.", "NotReadableError");
    };

    await expect(countArchLucidAzurePackageResourcesFromFile(file)).resolves.toBeNull();
  });

  it("still counts resources from a readable package", async () => {
    const file = packageFile([{ id: "resource-1" }, { id: "resource-2" }]);

    await expect(countArchLucidAzurePackageResourcesFromFile(file)).resolves.toBe(2);
  });

  it("distinguishes an empty inventory from an unavailable count", async () => {
    await expect(countArchLucidAzurePackageResourcesFromFile(packageFile([]))).resolves.toBe(0);
  });
});
