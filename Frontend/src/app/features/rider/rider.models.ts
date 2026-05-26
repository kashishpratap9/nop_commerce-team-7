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
  riderStatus: 'Online' | 'Offline' | string;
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
