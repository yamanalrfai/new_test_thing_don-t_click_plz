import { Component, inject, OnInit, signal } from '@angular/core';
import { BaseChartDirective } from 'ng2-charts';
import { DashboardService } from '../../../Core/Services/dashboard.service';
import { DashboardKpis } from '../../../Models/dashboard.model';
import { ChartConfiguration } from 'chart.js';
import { EVENT_TYPE_LABEL } from '../../../Core/enums';
import { RouterLink } from '@angular/router';
function getRole(): 'Admin' | 'SafetyManager' {
  const token = localStorage.getItem('token');
  if (!token) return 'SafetyManager';
  const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
  const role =
    payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ?? payload['role'];
  return role === 'Admin' ? 'Admin' : 'SafetyManager';
}
@Component({
  imports: [BaseChartDirective, RouterLink],
  selector: 'app-manager-dashboard',
  styleUrl: './manager-dashboard.css',
  templateUrl: './manager-dashboard.html',
})
export class ManagerDashboard implements OnInit{
  private service = inject(DashboardService);
   kpis = signal<DashboardKpis | null>(null);
  error = signal<string | null>(null);

  lineData: ChartConfiguration<'line'>['data'] = { labels: [], datasets: [] };
  barData: ChartConfiguration<'bar'>['data'] = { labels: [], datasets: [] };
  lineOptions: ChartConfiguration<'line'>['options'] = {
    responsive: true,
    scales: { y: { min: 0, max: 100 } },
  };
    barOptions: ChartConfiguration<'bar'>['options'] = { responsive: true };

  ngOnInit(): void {
    this.service.getKpis(getRole()).subscribe({
      next: k => this.kpis.set(k),
      error: () => this.error.set('Could not load dashboard data.'),
    });
       this.service.getFleetScoreHistory().subscribe(points => {
      this.lineData = {
        labels: points.map(p => new Date(p.weekStart).toLocaleDateString()),
        datasets: [{
          data: points.map(p => p.averageScore),
          label: 'Fleet average score',
          borderColor: '#2563EB',
          backgroundColor: 'rgba(37,99,235,.2)',
          fill: true,
          tension: 0.3,
        }],
         };
    });
     this.service.getEventsByType().subscribe(points => {
      this.barData = {
       labels: points.map(p =>
  typeof p.eventType === 'number'
    ? (EVENT_TYPE_LABEL[p.eventType] ?? String(p.eventType))
    : String(p.eventType)
),
        datasets: [{
          data: points.map(p => p.count),
          label: 'Events (last 30 days)',
          backgroundColor: '#F59E0B',
        }],
      };
    });
  }
}
