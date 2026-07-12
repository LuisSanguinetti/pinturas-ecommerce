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
  // Cheapest purchasable price across variants; present on list responses.
  minPrice?: number | null;
  // When an active promotion applies: discounted price + promo name (antes/ahora).
  promoPrice?: number | null;
  promoName?: string | null;
}

export interface Variant {
  id: string;
  productId: string;
  sku: string;
  color: string;
  sizeLiters: number;
  priceOverride: number | null;
  // Availability flag; present on the variants list endpoint.
  inStock?: boolean | null;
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
  // Active-promotion discount for this line; paid = unitPrice*quantity - lineDiscount.
  lineDiscount: number;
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

export enum DeliveryMethod {
  Pickup = 0,
  Delivery = 1,
}

// Fulfilment details required by checkout: phone always, address when Delivery.
export interface CheckoutInfo {
  deliveryMethod: DeliveryMethod;
  contactPhone: string;
  shippingAddress: string | null;
  shippingCity: string | null;
  notes: string | null;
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
  deliveryMethod: DeliveryMethod;
  contactPhone: string | null;
  shippingAddress: string | null;
  shippingCity: string | null;
  notes: string | null;
  // Hosted-checkout redirect; only on the checkout response, null until a real
  // payment provider is configured.
  paymentUrl?: string | null;
}

export const ORDER_STATUS_LABELS: Record<number, string> = {
  0: 'Pendiente',
  1: 'Pago pendiente',
  2: 'Pagado',
  3: 'En preparación',
  4: 'Enviado',
  5: 'Entregado',
  6: 'Cancelado',
  7: 'Pago rechazado',
  8: 'Reembolsado',
};
