// Mirrors Backend.Domain.Enums.DiscountType.
export enum DiscountType {
  Percentage = 0,
  Fixed = 1,
}

// Mirrors Backend.Domain.Enums.PromotionTargetType.
export enum PromotionTargetType {
  All = 0,
  Section = 1,
  Category = 2,
  Brand = 3,
  Product = 4,
}

export interface PromotionTarget {
  targetType: PromotionTargetType;
  targetId: string | null;
}

export interface Promotion {
  id: string;
  name: string;
  discountType: DiscountType;
  value: number;
  startsAt: string;
  endsAt: string;
  stackable: boolean;
  targets: PromotionTarget[];
}

export interface ImportOutcome {
  code: string;
  action: 'Insert' | 'Update' | 'Unchanged' | number;
  detail: string | null;
}

export interface ImportResult {
  dryRun: boolean;
  totalRows: number;
  inserted: number;
  updated: number;
  unchanged: number;
  outcomes: ImportOutcome[];
}
