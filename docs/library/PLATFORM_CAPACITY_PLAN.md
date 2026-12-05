> **Scope:** Contributor-reference — platform capacity plan for consumed Azure OpenAI and Azure AI Search accounts; not a buyer or operator cookbook.

> **Spine doc:** [`START_HERE.md`](../START_HERE.md).


# Platform capacity plan (consumed OpenAI / Search)

ArchLucid Container Apps **consume** platform-owned Azure OpenAI and Azure AI Search accounts (see **TB-093** / **TB-096**). This document records sizing expectations enforced by Terraform `check` blocks (**TB-916**).

## Azure OpenAI

- **Region:** must match `azure_openai_expected_location` (pilot default `eastus`).
- **Deployments:** when `azure_openai_endpoint` is wired, both chat and embedding deployment names must be set in tfvars.
- **TPM / SKU:** operators document per-model TPM in the platform runbook; Terraform asserts account region today. Deployment SKU assertions require platform data-source wiring when the provider exposes stable deployment reads.

## Azure AI Search

- **Region:** must match `azure_search_expected_location`.
- **Scale:** `replica_count` and `partition_count` on the consumed service must be at least `azure_search_minimum_replica_count` and `azure_search_minimum_partition_count` (defaults: 1 / 1).

## Review cadence

Reconcile these minimums when pilot concurrency or corpus size changes (**TB-947**, **G-SCALE-01**).