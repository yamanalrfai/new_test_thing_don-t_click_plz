import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';

import { ScoreRuleService } from '../../../../Core/Services/score-rule-service';
import { ToastService } from '../../../../Core/Services/toast-service';
import { extractApiError } from '../../../../Models/user.models';
import { ScoreRule } from '../../../../Models/score-rule.models';
import { EVENT_TYPE_LABELS, EventType } from '../../../../Models/trip.models';

@Component({
  selector: 'app-score-rules-management',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './score-rules-management.html',
  styleUrl: './score-rules-management.css'
})
export class ScoreRulesManagement implements OnInit {
  private readonly scoreRuleService = inject(ScoreRuleService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly cdr = inject(ChangeDetectorRef);

  readonly expectedRuleCount = 5;
  rules: ScoreRule[] = [];
  loading = false;
  loadError = '';
  saving = false;
  editingRule: ScoreRule | null = null;
  formError = '';

  readonly form = this.fb.nonNullable.group({
    penaltyPoints: [
      1,
      [
        Validators.required,
        Validators.min(1),
        Validators.max(100),
        control => Number.isInteger(Number(control.value)) ? null : { integer: true }
      ]
    ],
    isActive: [true]
  });

  ngOnInit(): void {
    this.loadRules();
  }

  get sortedRules(): ScoreRule[] {
    return [...this.rules].sort((a, b) => Number(a.eventType) - Number(b.eventType));
  }

  get hasUnexpectedRuleCount(): boolean {
    return !this.loading && !this.loadError && this.rules.length !== this.expectedRuleCount;
  }

  loadRules(): void {
    this.loading = true;
    this.loadError = '';
    this.scoreRuleService.getRules()
      .pipe(finalize(() => {
        this.loading = false;
        this.cdr.markForCheck();
      }))
      .subscribe({
        next: rules => {
          this.rules = rules;
          this.cdr.markForCheck();
        },
        error: error => {
          this.loadError = extractApiError(error, 'Unable to load score rules.');
          this.cdr.markForCheck();
        }
      });
  }

  openEditor(rule: ScoreRule): void {
    this.editingRule = rule;
    this.formError = '';
    this.form.reset({
      penaltyPoints: rule.penaltyPoints,
      isActive: rule.isActive
    });
  }

  closeEditor(): void {
    if (this.saving) return;
    this.editingRule = null;
    this.formError = '';
  }

  saveRule(): void {
    const rule = this.editingRule;
    if (!rule || this.saving) return;
    this.formError = '';
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving = true;
    this.scoreRuleService.updateRule(rule.id, this.form.getRawValue())
      .pipe(finalize(() => {
        this.saving = false;
        this.cdr.markForCheck();
      }))
      .subscribe({
        next: updated => {
          this.rules = this.rules.map(current => current.id === updated.id ? updated : current);
          this.editingRule = null;
          this.toast.success(`${this.eventTypeLabel(updated.eventType)} rule updated.`);
          this.cdr.markForCheck();
        },
        error: error => {
          this.formError = extractApiError(error, 'Unable to update score rule.');
          this.cdr.markForCheck();
        }
      });
  }

  eventTypeLabel(value: EventType | string | number): string {
    return EVENT_TYPE_LABELS[Number(value) as EventType] ?? String(value);
  }
}
