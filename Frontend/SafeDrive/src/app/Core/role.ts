export type Role = 'Admin' | 'SafetyManager' | 'Driver' | null;

export function getRole(): Role {
  const token = localStorage.getItem('token');
  if (!token) return null;
  try {
    const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
    const role =
      payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ?? payload['role'];
    return role === 'Admin' || role === 'SafetyManager' || role === 'Driver' ? role : null;
  } catch {
    return null;
  }
}