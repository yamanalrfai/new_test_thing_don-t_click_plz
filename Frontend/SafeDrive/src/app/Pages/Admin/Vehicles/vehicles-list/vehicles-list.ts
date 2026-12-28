import { ChangeDetectorRef, Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule, ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { Observable, Subject, Subscription, debounceTime, distinctUntilChanged, finalize, map } from 'rxjs';

import { ToastService } from '../../../../Core/Services/toast-service';
import { VehicleService } from '../../../../Core/Services/vehicle-service';
import { extractApiError } from '../../../../Models/user.models';
import {
  CreateVehicleRequest,
  UpdateVehicleRequest,
  Vehicle,
  VehicleSortField,
  VehicleType
} from '../../../../Models/vehicle.models';

@Component({
  selector: 'app-vehicles-list',
  standalone: true,
  imports: [FormsModule, ReactiveFormsModule],
  templateUrl: './vehicles-list.html',
  styleUrl: './vehicles-list.css'
})
export class VehiclesList implements OnInit, OnDestroy {
  private readonly vehiclesApi = inject(VehicleService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly searchInput$ = new Subject<string>();
  private searchSub?: Subscription;
  private previewUrl: string | null = null;

  vehicles: Vehicle[] = [];
  loading = false;
  saving = false;
  loadError = '';
  formError = '';
  searchTerm = '';
  selectedType: '' | VehicleType = '';
  selectedStatus: '' | 'active' | 'inactive' = '';
  sortBy: VehicleSortField = 'PlateNumber';
  sortDirection: 'asc' | 'desc' = 'asc';
  page = 1;
  pageSize = 10;
  totalCount = 0;
  editorOpen = false;
  editingVehicle: Vehicle | null = null;
  deactivateTarget: Vehicle | null = null;
  selectedFile: File | null = null;
  imagePreview: string | null = null;
  readonly maxYear = new Date().getFullYear() + 1;
  readonly vehicleTypes: { value: VehicleType; label: string }[] = [
    { value: 1, label: 'Car' },
    { value: 2, label: 'Truck' },
    { value: 3, label: 'Van' }
  ];

  readonly form = this.fb.nonNullable.group({
    plateNumber: ['', [Validators.required, Validators.maxLength(20)]],
    model: ['', [Validators.required, Validators.maxLength(100)]],
    type: [1 as VehicleType, Validators.required],
    year: [new Date().getFullYear(), [Validators.required, Validators.min(1990), Validators.max(this.maxYear)]]
  });

  ngOnInit(): void {
    this.searchSub = this.searchInput$
      .pipe(debounceTime(300), distinctUntilChanged())
      .subscribe(value => {
        this.searchTerm = value;
        this.resetAndLoad();
      });
    this.loadVehicles();
  }

  requestDeactivate(vehicle: Vehicle): void {
    this.formError = '';
    this.deactivateTarget = vehicle;
  }

  ngOnDestroy(): void {
    this.searchSub?.unsubscribe();
    this.clearImagePreview();
  }

  get existingImageUrl(): string | null {
    return this.editingVehicle ? this.photoUrl(this.editingVehicle) : null;
  }

  get totalPages(): number {
    return Math.max(1, Math.ceil(this.totalCount / this.pageSize));
  }

  get rangeStart(): number {
    return this.totalCount === 0 ? 0 : (this.page - 1) * this.pageSize + 1;
  }

  get rangeEnd(): number {
    return Math.min(this.page * this.pageSize, this.totalCount);
  }

  onSearchInput(value: string): void {
    this.searchInput$.next(value);
  }

  onFilterChange(): void {
    this.resetAndLoad();
  }

  clearFilters(): void {
    this.searchTerm = '';
    this.selectedType = '';
    this.selectedStatus = '';
    this.sortBy = 'PlateNumber';
    this.sortDirection = 'asc';
    this.resetAndLoad();
  }

  previousPage(): void {
    if (this.loading || this.page <= 1) return;
    this.page--;
    this.loadVehicles();
  }

  nextPage(): void {
    if (this.loading || this.page >= this.totalPages) return;
    this.page++;
    this.loadVehicles();
  }

  reload(): void {
    this.loadVehicles();
  }

  openCreate(): void {
    this.editingVehicle = null;
    this.formError = '';
    this.selectedFile = null;
    this.clearImagePreview();
    this.form.reset({
      plateNumber: '',
      model: '',
      type: 1,
      year: new Date().getFullYear()
    });
    this.editorOpen = true;
  }

  openEdit(vehicle: Vehicle): void {
    this.editingVehicle = vehicle;
    this.formError = '';
    this.selectedFile = null;
    this.clearImagePreview();
    this.form.reset({
      plateNumber: vehicle.plateNumber,
      model: vehicle.model,
      type: vehicle.type,
      year: vehicle.year
    });
    this.editorOpen = true;
  }

  closeEditor(): void {
    if (this.saving) return;
    this.editorOpen = false;
    this.selectedFile = null;
    this.clearImagePreview();
  }

  onImageSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;
    this.formError = '';
    if (!file) return;
    if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type)) {
      this.formError = 'Choose a JPEG, PNG, or WebP image.';
      input.value = '';
      return;
    }
    if (file.size > 3 * 1024 * 1024) {
      this.formError = 'The image must be 3 MB or smaller.';
      input.value = '';
      return;
    }

    this.selectedFile = file;
    this.clearImagePreview();
    this.previewUrl = URL.createObjectURL(file);
    this.imagePreview = this.previewUrl;
  }

  saveVehicle(): void {
    if (this.saving) return;
    this.formError = '';
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const request: CreateVehicleRequest = {
      plateNumber: raw.plateNumber.trim(),
      model: raw.model.trim(),
      type: raw.type,
      year: raw.year,
      photoUrl: null
    };
    const target = this.editingVehicle;
    this.saving = true;
    const save$: Observable<Vehicle> = target
      ? this.vehiclesApi.updateVehicle(target.id, {
        ...request,
        isActive: target.isActive
      }).pipe(map(() => target))
      : this.vehiclesApi.createVehicle(request);

    save$.subscribe({
        next: savedVehicle => {
          if (!this.selectedFile) {
            this.saving = false;
            this.finishSave(target ? 'Vehicle updated.' : 'Vehicle created.');
            return;
          }
          this.uploadImage(savedVehicle, target ? 'Vehicle updated.' : 'Vehicle created.');
        },
        error: error => {
          this.saving = false;
          this.formError = extractApiError(error, 'Unable to save vehicle.');
          this.cdr.markForCheck();
        }
      });
  }

  confirmDeactivate(): void {
    const target = this.deactivateTarget;
    if (!target || this.saving) return;
    this.saving = true;
    this.vehiclesApi.deactivateVehicle(target.id)
      .pipe(finalize(() => {
        this.saving = false;
        this.cdr.markForCheck();
      }))
      .subscribe({
        next: () => {
          this.deactivateTarget = null;
          this.toast.success(`${target.plateNumber} was deactivated.`);
          this.loadVehicles();
        },
        error: error => {
          this.toast.error(extractApiError(error, 'Unable to deactivate vehicle.'));
        }
      });
  }

  activate(vehicle: Vehicle): void {
    if (this.saving) return;
    this.saving = true;
    const request: UpdateVehicleRequest = {
      plateNumber: vehicle.plateNumber,
      model: vehicle.model,
      type: vehicle.type,
      year: vehicle.year,
      photoUrl: null,
      isActive: true
    };
    this.vehiclesApi.updateVehicle(vehicle.id, request)
      .pipe(finalize(() => {
        this.saving = false;
        this.cdr.markForCheck();
      }))
      .subscribe({
        next: () => {
          this.toast.success(`${vehicle.plateNumber} was reactivated.`);
          this.loadVehicles();
        },
        error: error => {
          this.toast.error(extractApiError(error, 'Unable to reactivate vehicle.'));
        }
      });
  }

  photoUrl(vehicle: Vehicle): string | null {
    return this.vehiclesApi.resolveImageUrl(vehicle.photoUrl);
  }

  typeLabel(type: VehicleType): string {
    return this.vehicleTypes.find(item => item.value === type)?.label ?? 'Unknown';
  }

  private uploadImage(vehicle: Vehicle, successMessage: string): void {
    const file = this.selectedFile;
    if (!file) return;
    this.vehiclesApi.uploadVehicleImage(vehicle.id, file)
      .pipe(finalize(() => {
        this.saving = false;
        this.cdr.markForCheck();
      }))
      .subscribe({
        next: () => this.finishSave(`${successMessage} Photo uploaded.`),
        error: error => {
          this.editorOpen = false;
          this.selectedFile = null;
          this.clearImagePreview();
          this.toast.error(
            `${successMessage} However, the photo upload failed: ${extractApiError(error, 'Unable to upload vehicle photo.')}`
          );
          this.loadVehicles();
        }
      });
  }

  private finishSave(message: string): void {
    this.saving = false;
    this.editorOpen = false;
    this.selectedFile = null;
    this.clearImagePreview();
    this.toast.success(message);
    this.loadVehicles();
  }

  private resetAndLoad(): void {
    this.page = 1;
    this.loadVehicles();
  }

  private loadVehicles(): void {
    this.loading = true;
    this.loadError = '';
    const status = this.selectedStatus;
    this.vehiclesApi.getVehicles({
      searchTerm: this.searchTerm.trim() || undefined,
      type: this.selectedType || undefined,
      isActive: status ? status === 'active' : undefined,
      sortBy: this.sortBy,
      sortDirection: this.sortDirection,
      pageNumber: this.page,
      pageSize: this.pageSize
    })
      .pipe(finalize(() => {
        this.loading = false;
        this.cdr.markForCheck();
      }))
      .subscribe({
        next: result => {
          this.vehicles = result.items;
          this.totalCount = result.totalCount;
          if (this.page > this.totalPages) {
            this.page = this.totalPages;
            this.loadVehicles();
          }
          this.cdr.markForCheck();
        },
        error: error => {
          this.loadError = extractApiError(error, 'Unable to load vehicles.');
          this.cdr.markForCheck();
        }
      });
  }

  private clearImagePreview(): void {
    if (this.previewUrl) URL.revokeObjectURL(this.previewUrl);
    this.previewUrl = null;
    this.imagePreview = null;
  }
}
