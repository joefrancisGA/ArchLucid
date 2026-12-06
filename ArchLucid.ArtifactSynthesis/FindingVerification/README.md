# Finding Verification DOCX renderer pilot

Only the Finding Verification report's Word download uses this switch. The general architecture Word exports are not included. The renderer consumes an already-authorized and hydrated report model, so scope checks, sealed manifest checks, stored report hashes, and Markdown exports are unchanged.

The host selects a renderer at startup:

| Host setting `FindingVerification__DocxRenderer` | Implementation |
| --- | --- |
| Unset or `OpenXml` | Current Open XML SDK renderer (default). |
| `Package` | Alternate renderer using .NET ZIP and XML APIs. |

Try `Package` on a staging host. Download a Finding Verification Word report from a sealed review and check the package references, findings table, and provenance sections. Set the value back to `OpenXml` (or remove it) and restart the host to roll back. This does not require a data migration. The pilot does not remove Open XML from the host image or change how the host is deployed.
