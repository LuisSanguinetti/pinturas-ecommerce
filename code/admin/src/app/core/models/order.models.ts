// Mirrors Backend.Domain.Enums.OrderStatus (int-backed).
export enum OrderStatus {
  Pending = 0,
  PaymentPending = 1,
  Paid = 2,
  Processing = 3,
  Shipped = 4,
  Delivered = 5,
  Cancelled = 6,
  PaymentFailed = 7,
  Refunded = 8,
}

export const ORDER_STATUS_LABELS: Record<OrderStatus, string> = {
  [OrderStatus.Pending]: 'Pending',
  [OrderStatus.PaymentPending]: 'Payment pending',
  [OrderStatus.Paid]: 'Paid',
  [OrderStatus.Processing]: 'Processing',
  [OrderStatus.Shipped]: 'Shipped',
  [OrderStatus.Delivered]: 'Delivered',
  [OrderStatus.Cancelled]: 'Cancelled',
  [OrderStatus.PaymentFailed]: 'Payment failed',
  [OrderStatus.Refunded]: 'Refunded',
};

export enum DeliveryMethod {
  Pickup = 0,
  Delivery = 1,
}

export const DELIVERY_METHOD_LABELS: Record<DeliveryMethod, string> = {
  [DeliveryMethod.Pickup]: 'Pickup at store',
  [DeliveryMethod.Delivery]: 'Home delivery',
};

export interface Order {
  id: string;
  customerId: string;
  status: OrderStatus;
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
}

export interface OrderItem {
  id: string;
  variantId: string;
  quantity: number;
  unitPriceAtPurchase: number;
}
