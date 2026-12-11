/** Canonical omission copy when a buyer-trail hop has no stored relationship (graph + path crosswalk). */
export const BUYER_TRAIL_RELATIONSHIP_NOT_STORED_LABEL = "Relationship was not stored." as const;

/** Canvas edge labels omit the trailing period; prose uses {@link BUYER_TRAIL_RELATIONSHIP_NOT_STORED_LABEL}. */
export const BUYER_TRAIL_RELATIONSHIP_NOT_STORED_CANVAS_LABEL = "Relationship was not stored" as const;