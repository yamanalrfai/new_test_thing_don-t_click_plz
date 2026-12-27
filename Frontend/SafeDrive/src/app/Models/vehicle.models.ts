export type VehicleType = 1 | 2 | 3;
export type VehicleSortField = 'PlateNumber' | 'Model' | 'Year' | 'Type';

export interface Vehicle {
  id: number;
  plateNumber: string;
  model: string;
  type: VehicleType;
  year: number;
  photoUrl: string | null;
  isActive: boolean;
}

export interface VehiclePage {
  items: Vehicle[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
}

export interface VehicleFilter {
  searchTerm?: string;
  type?: VehicleType;
  isActive?: boolean;
  sortBy: VehicleSortField;
  sortDirection: 'asc' | 'desc';
  pageNumber: number;
  pageSize: number;
}

export interface CreateVehicleRequest {
  plateNumber: string;
  model: string;
  type: VehicleType;
  year: number;
  photoUrl: null;
}

export interface UpdateVehicleRequest extends CreateVehicleRequest {
  isActive: boolean;
}
