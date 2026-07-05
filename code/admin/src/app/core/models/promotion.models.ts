// Mirrors Backend.Domain.Enums.DiscountType.
export enum DiscountType {
  Percentage = 0,
  Fixed = 1,
}

export interface Promotion {
  id: string;
  name: string;
  discountType: DiscountType;
  value: number;
  startsAt: string;
  endsAt: string;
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
