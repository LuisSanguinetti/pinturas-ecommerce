export interface Section {
  id: string;
  name: string;
  slug: string;
}

export interface Brand {
  id: string;
  name: string;
}

export interface Category {
  id: string;
  name: string;
  slug: string;
  parentCategoryId: string | null;
  sectionId: string | null;
}

export interface Product {
  id: string;
  code: string;
  name: string;
  description: string | null;
  sectionId: string | null;
  categoryId: string | null;
  brandId: string | null;
  basePrice: number;
  ivaRate: number;
  imesiRate: number;
  imageUrl: string | null;
}

export interface Variant {
  id: string;
  productId: string;
  sku: string;
  color: string;
  sizeLiters: number;
  priceOverride: number | null;
}

export interface Inventory {
  variantId: string;
  quantityOnHand: number;
  quantityReserved: number;
}

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
}
