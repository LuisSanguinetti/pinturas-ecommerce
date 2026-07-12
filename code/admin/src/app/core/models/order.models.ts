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
  [OrderStatus.Pending]: 'Pendiente',
  [OrderStatus.PaymentPending]: 'Pago pendiente',
  [OrderStatus.Paid]: 'Pagado',
  [OrderStatus.Processing]: 'En preparación',
  [OrderStatus.Shipped]: 'Enviado',
  [OrderStatus.Delivered]: 'Entregado',
  [OrderStatus.Cancelled]: 'Cancelado',
  [OrderStatus.PaymentFailed]: 'Pago fallido',
  [OrderStatus.Refunded]: 'Reembolsado',
};

export enum DeliveryMethod {
  Pickup = 0,
  Delivery = 1,
}

export const DELIVERY_METHOD_LABELS: Record<DeliveryMethod, string> = {
  [DeliveryMethod.Pickup]: 'Retiro en tienda',
  [DeliveryMethod.Delivery]: 'Envío a domicilio',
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
  // Total promotion discount applied to this line. Paid = unitPrice*qty - lineDiscount.
  lineDiscount: number;
}
