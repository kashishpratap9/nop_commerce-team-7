export interface RiderSession {
  authenticated: boolean;
  customerId: number;
  name: string;
  email: string;
  isRider: boolean;
  riderId?: number;
}

export interface RiderProfile {
  id: number;
  customerId: number;
  name: string;
  email: string;
  phone: string;
  riderStatus: string;
  availability: boolean;
  vehicleType: string;
  licenseNumber: string;
  currentLocation: string;
  isApproved: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface RiderDashboardData {
  riderId: number;
  riderName: string;
  riderStatus: string;
  availability: boolean;
  isApproved: boolean;
  vehicleType: string;
  currentLocation: string;
  activeDeliveries: number;
  activeOrderId: number;
  activeOrderIds: number[];
  availableOrders: number;
  deliveredCount: number;
  earnings: number;
}

export interface RiderOnboardRequest {
  vehicleType: string;
  licenseNumber: string;
  currentLocation?: string;
  availability?: boolean;
}

export interface RiderStatusRequest {
  isOnline: boolean;
  availability: boolean;
}

export interface RiderOrderItemSummary {
  productId: number;
  itemName: string;
  quantity: number;
  unitPrice: number;
  totalPrice: number;
}

export interface RiderOrderCustomerInfo {
  customerId: number;
  customerName: string;
  email?: string;
}

export interface RiderDeliveryAddress {
  firstName?: string;
  lastName?: string;
  company?: string;
  address1?: string;
  address2?: string;
  city?: string;
  stateProvince?: string;
  country?: string;
  zipPostalCode?: string;
  phoneNumber?: string;
  latitude?: number | null;
  longitude?: number | null;
}

export interface RiderOrderDetails {
  orderId: number;
  deliveryOrderId: number;
  customOrderNumber?: string;
  orderTotal: number;
  currencyCode?: string;
  deliveryStatus: 'Pending' | 'Assigned' | 'Out for Delivery' | 'Delivered' | string;
  assignedAtUtc?: string;
  createdOnUtc?: string;
  customer: RiderOrderCustomerInfo;
  deliveryAddress: RiderDeliveryAddress;
  deliveryInstructions?: string;
  items: RiderOrderItemSummary[];
}
