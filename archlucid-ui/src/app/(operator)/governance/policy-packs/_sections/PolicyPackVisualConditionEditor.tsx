"use client";

import { cn } from "@/lib/utils";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  VISUAL_CATEGORY_OPTIONS,
  VISUAL_SEVERITY_OPTIONS,
  type VisualBuilderState,
  type VisualConditionField,
  type VisualConditionNode,
  type VisualPredicateOperator,
} from "@/lib/policy/policy-pack-visual-builder";
import { OPERATOR_NAV_GROUP_LABEL, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

const FIELD_OPTIONS: VisualConditionField[] = [
  "finding.severity",
  "finding.category",
  "finding.message",
  "manifest.systemName",
  "manifest.environment",
];

const OPERATOR_OPTIONS: VisualPredicateOperator[] = [
  "equals",
  "notEquals",
  "contains",
  "startsWith",
  "endsWith",
  "severityAtLeast",
  "categoryIn",
];

function updateGroupChildren(
  node: VisualConditionNode,
  path: number[],
  updater: (children: VisualConditionNode[]) => VisualConditionNode[],
): VisualConditionNode {
  if (node.type !== "group") {
    return node;
  }

  if (path.length === 0) {
    return { ...node, children: updater(node.children) };
  }

  const [index, ...rest] = path;
  const nextChildren = node.children.map((child, childIndex) =>
    childIndex === index ? updateGroupChildren(child, rest, updater) : child,
  );

  return { ...node, children: nextChildren };
}

function replaceNodeAtPath(
  root: VisualConditionNode,
  path: readonly number[],
  replacement: VisualConditionNode,
): VisualConditionNode {
  if (path.length === 0) {
    return replacement;
  }

  const [index, ...rest] = path;

  return updateGroupChildren(root, [], (children) =>
    children.map((child, childIndex) => {
      if (childIndex !== index) {
        return child;
      }

      return rest.length === 0 ? replacement : replaceNodeAtPath(child, rest, replacement);
    }),
  );
}

function pathKey(path: readonly number[]): string {
  return path.length === 0 ? "root" : path.join("-");
}

type VisualConditionNodeEditorProps = {
  readonly node: VisualConditionNode;
  readonly path: readonly number[];
  readonly canMutatePacks: boolean;
  readonly root: VisualConditionNode;
  readonly onRootChange: (nextRoot: VisualConditionNode) => void;
};

function VisualConditionNodeEditor(props: VisualConditionNodeEditorProps): React.ReactElement | null {
  const { node, path, canMutatePacks, root, onRootChange } = props;

  if (node.type === "group") {
    return (
      <div
        className={cn("space-y-2 rounded border border-border p-3", path.length > 0 && "ml-2 border-dashed")}
        data-testid={`visual-condition-group-${pathKey(path)}`}
      >
        <label className={cn("flex items-center gap-2 text-muted-foreground", OPERATOR_TYPOGRAPHY.helper)}>
          Group combinator
          <select
            className={cn("rounded border border-input bg-background px-2 py-1", OPERATOR_TYPOGRAPHY.body)}
            value={node.combinator}
            disabled={!canMutatePacks}
            onChange={(event) => {
              const combinator = event.target.value === "or" ? "or" : "and";
              onRootChange(replaceNodeAtPath(root, path, { ...node, combinator }));
            }}
          >
            <option value="and">and</option>
            <option value="or">or</option>
          </select>
        </label>
        {node.children.length === 0 ? (
          <p className={cn("text-muted-foreground", OPERATOR_TYPOGRAPHY.helper)}>Empty group — add conditions at the root.</p>
        ) : (
          node.children.map((child, index) => (
            <VisualConditionNodeEditor
              key={pathKey([...path, index])}
              node={child}
              path={[...path, index]}
              canMutatePacks={canMutatePacks}
              root={root}
              onRootChange={onRootChange}
            />
          ))
        )}
      </div>
    );
  }

  const leaf = node;

  return (
    <div
      key={pathKey(path)}
      className="grid gap-2 rounded border border-border p-3 sm:grid-cols-3"
      data-testid={`visual-condition-leaf-${pathKey(path)}`}
    >
      <select
        className={cn("rounded border border-input bg-background px-2 py-1", OPERATOR_TYPOGRAPHY.body)}
        value={leaf.field}
        disabled={!canMutatePacks}
        onChange={(event) => {
          const field = event.target.value as VisualConditionField;
          onRootChange(replaceNodeAtPath(root, path, { ...leaf, field }));
        }}
      >
        {FIELD_OPTIONS.map((field) => (
          <option key={field} value={field}>
            {field}
          </option>
        ))}
      </select>
      <select
        className={cn("rounded border border-input bg-background px-2 py-1", OPERATOR_TYPOGRAPHY.body)}
        value={leaf.operator}
        disabled={!canMutatePacks}
        onChange={(event) => {
          const operator = event.target.value as VisualPredicateOperator;
          onRootChange(replaceNodeAtPath(root, path, { ...leaf, operator }));
        }}
      >
        {OPERATOR_OPTIONS.map((operator) => (
          <option key={operator} value={operator}>
            {operator}
          </option>
        ))}
      </select>
      {leaf.operator === "severityAtLeast" ? (
        <select
          className={cn("rounded border border-input bg-background px-2 py-1", OPERATOR_TYPOGRAPHY.body)}
          value={leaf.value}
          disabled={!canMutatePacks}
          onChange={(event) => {
            onRootChange(replaceNodeAtPath(root, path, { ...leaf, value: event.target.value }));
          }}
        >
          {VISUAL_SEVERITY_OPTIONS.map((severity) => (
            <option key={severity} value={severity}>
              {severity}
            </option>
          ))}
        </select>
      ) : leaf.operator === "categoryIn" ? (
        <select
          className={cn("rounded border border-input bg-background px-2 py-1", OPERATOR_TYPOGRAPHY.body)}
          value={leaf.value}
          disabled={!canMutatePacks}
          onChange={(event) => {
            onRootChange(replaceNodeAtPath(root, path, { ...leaf, value: event.target.value }));
          }}
        >
          {VISUAL_CATEGORY_OPTIONS.map((category) => (
            <option key={category} value={category}>
              {category}
            </option>
          ))}
        </select>
      ) : (
        <Input
          value={leaf.value}
          disabled={!canMutatePacks}
          onChange={(event) => {
            onRootChange(replaceNodeAtPath(root, path, { ...leaf, value: event.target.value }));
          }}
        />
      )}
    </div>
  );
}

export type PolicyPackVisualConditionEditorProps = {
  readonly canMutatePacks: boolean;
  readonly builderState: VisualBuilderState;
  readonly syncFromBuilder: (nextState: VisualBuilderState) => void;
  readonly onAddLeafCondition: () => void;
  readonly onAddGroupCondition: () => void;
};

export function PolicyPackVisualConditionEditor(props: PolicyPackVisualConditionEditorProps): React.ReactElement {
  const { canMutatePacks, builderState, syncFromBuilder, onAddLeafCondition, onAddGroupCondition } = props;

  const onRootChange = (nextRoot: VisualConditionNode) => {
    syncFromBuilder({
      ...builderState,
      root: nextRoot.type === "group" ? nextRoot : builderState.root,
    });
  };

  return (
    <div className="space-y-3 lg:col-span-6">
      <p className={cn("text-muted-foreground", OPERATOR_NAV_GROUP_LABEL)}>Conditions</p>
      <div className="flex flex-wrap gap-2">
        <Button type="button" size="sm" variant="outline" disabled={!canMutatePacks} onClick={onAddLeafCondition}>
          Add condition
        </Button>
        <Button type="button" size="sm" variant="outline" disabled={!canMutatePacks} onClick={onAddGroupCondition}>
          Add group
        </Button>
      </div>

      {builderState.root.type === "group" && builderState.root.children.length === 0 ? (
        <p className={cn("text-muted-foreground", OPERATOR_TYPOGRAPHY.body)}>No conditions yet — add a leaf or load a template.</p>
      ) : null}

      {builderState.root.type === "group"
        ? builderState.root.children.map((child, index) => (
            <VisualConditionNodeEditor
              key={pathKey([index])}
              node={child}
              path={[index]}
              canMutatePacks={canMutatePacks}
              root={builderState.root}
              onRootChange={onRootChange}
            />
          ))
        : null}

      <label className={cn("block text-muted-foreground", OPERATOR_NAV_GROUP_LABEL)}>
        Compliance rule keys (comma-separated)
        <Input
          className={cn("mt-1 font-mono", OPERATOR_TYPOGRAPHY.body)}
          value={builderState.complianceRuleKeys.join(", ")}
          disabled={!canMutatePacks}
          onChange={(event) => {
            const keys = event.target.value
              .split(",")
              .map((part) => part.trim())
              .filter((part) => part.length > 0);
            syncFromBuilder({ ...builderState, complianceRuleKeys: keys });
          }}
        />
      </label>
    </div>
  );
}