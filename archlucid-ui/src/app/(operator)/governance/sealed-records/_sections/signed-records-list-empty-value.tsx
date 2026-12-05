import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

import { SIGNED_RECORDS_LIST_VERSION_UNKNOWN } from "./signed-records-list-copy";

export type SignedRecordsListEmptyValueProps = {
  readonly fieldLabel: string;
};

/** Use the same field-specific missing-value copy visually and in the accessibility tree. */
export function SignedRecordsListEmptyValue(props: SignedRecordsListEmptyValueProps): React.JSX.Element {
  const message = props.fieldLabel === "Version"
    ? SIGNED_RECORDS_LIST_VERSION_UNKNOWN
    : `${props.fieldLabel} unavailable.`;

  return (
    <span className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>
      {message}
    </span>
  );
}
