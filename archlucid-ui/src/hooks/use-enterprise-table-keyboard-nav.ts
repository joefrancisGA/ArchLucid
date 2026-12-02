import { useCallback, useState, type KeyboardEvent } from "react";

export type UseEnterpriseTableKeyboardNavOptions = {
  readonly rowCount: number;
  readonly onActivateRow: (index: number) => void;
};

export type UseEnterpriseTableKeyboardNavResult = {
  readonly focusedRowIndex: number;
  readonly onTableKeyDown: (event: KeyboardEvent) => void;
  readonly isRowFocused: (index: number) => boolean;
};

/** j/k row focus and Enter activation for dense enterprise finding tables. */
export function useEnterpriseTableKeyboardNav(
  options: UseEnterpriseTableKeyboardNavOptions,
): UseEnterpriseTableKeyboardNavResult {
  const [rowIndex, setRowIndex] = useState(0);
  const lastRowIndex = Math.max(0, options.rowCount - 1);
  const focusedRowIndex = Math.min(rowIndex, lastRowIndex);

  const onTableKeyDown = useCallback(
    (event: KeyboardEvent) => {
      if (options.rowCount <= 0) {
        return;
      }

      if (event.key === "j" || event.key === "ArrowDown") {
        event.preventDefault();
        setRowIndex((index) => Math.min(lastRowIndex, index + 1));

        return;
      }

      if (event.key === "k" || event.key === "ArrowUp") {
        event.preventDefault();
        setRowIndex((index) => Math.max(0, Math.min(index, lastRowIndex) - 1));

        return;
      }

      if (event.key === "Enter" || event.key === " ") {
        event.preventDefault();
        options.onActivateRow(focusedRowIndex);
      }
    },
    [focusedRowIndex, lastRowIndex, options],
  );

  const isRowFocused = useCallback((index: number) => index === focusedRowIndex, [focusedRowIndex]);

  return {
    focusedRowIndex,
    onTableKeyDown,
    isRowFocused,
  };
}
