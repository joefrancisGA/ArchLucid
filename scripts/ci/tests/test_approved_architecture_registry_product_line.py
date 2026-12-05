"""The approved-architecture registry must be admitted through the product-line gate."""

import json

from scripts.ci import build_product_capability_map as capability_map


def test_approved_architecture_registry_map_matches_architecture_only_generator_assignment():
    name = "ArchLucid.Api.Controllers.Governance.ApprovedArchitectureRegistryController"
    canonical = json.loads(capability_map.OUTPUT_PATH.read_text(encoding="utf-8"))
    entries = [row for row in canonical["controllers"] if row["typeName"] == name]
    assert entries == [{
        "typeName": name,
        "capability": "governance",
        "productLine": "architecture",
        "status": "assigned",
        "ownerNote": None,
    }]
    assert entries[0] == capability_map.classify_controller(name)
