// Mirrors the .NET API response contracts.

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

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
}

export interface CartItem {
  id: string;
  variantId: string;
  productId: string;
  productName: string;
  variantLabel: string;
  unitPrice: number;
  quantity: number;
  imageUrl: string | null;
}

export interface Cart {
  id: string;
  cartToken: string;
  items: CartItem[];
}

export interface AuthResponse {
  sessionToken: string;
  customerId: string;
  email: string;
  fullName: string;
}

export interface Order {
  id: string;
  customerId: string;
  status: number;
  subtotal: number;
  discount: number;
  taxTotal: number;
  total: number;
  placedAt: string;
}
