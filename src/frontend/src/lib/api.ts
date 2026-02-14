// API client for communicating with the .NET backend.
// Handles JWT token management and tenant-scoped requests.

const API_BASE = '';

interface LoginRequest {
  username: string;
  password: string;
}

interface LoginResponse {
  token: string;
  username: string;
  fullName: string;
  role: string;
  tenantId: string;
  expiresAt: string;
}

export interface Patient {
  id: string;
  firstName: string;
  lastName: string;
  phone: string;
  email: string;
  dateOfBirth: string | null;
  gender: string;
  address: string;
  medicalNotes: string;
  isActive: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface CreatePatientRequest {
  firstName: string;
  lastName: string;
  phone: string;
  email: string;
  dateOfBirth: string | null;
  gender: string;
  address: string;
  medicalNotes: string;
}

// ─── Auth helpers ──────────────────────────────────────────────────

export function getToken(): string | null {
  if (typeof window === 'undefined') return null;
  return localStorage.getItem('token');
}

export function getUser(): LoginResponse | null {
  if (typeof window === 'undefined') return null;
  const data = localStorage.getItem('user');
  return data ? JSON.parse(data) : null;
}

export function isAuthenticated(): boolean {
  const token = getToken();
  const user = getUser();
  if (!token || !user) return false;
  return new Date(user.expiresAt) > new Date();
}

export function logout(): void {
  localStorage.removeItem('token');
  localStorage.removeItem('user');
  window.location.href = '/login';
}

export function getUserRole(): string {
  const user = getUser();
  return user?.role || '';
}

export function canModify(): boolean {
  const role = getUserRole();
  return role === 'Admin' || role === 'User';
}

export function canDelete(): boolean {
  return getUserRole() === 'Admin';
}

// ─── API methods ───────────────────────────────────────────────────

async function apiFetch(url: string, options: RequestInit = {}): Promise<Response> {
  const token = getToken();
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...(options.headers as Record<string, string>),
  };

  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
  }

  const response = await fetch(`${API_BASE}${url}`, {
    ...options,
    headers,
  });

  // If unauthorized, redirect to login
  if (response.status === 401) {
    logout();
    throw new Error('Session expired');
  }

  return response;
}

export async function login(request: LoginRequest): Promise<LoginResponse> {
  const res = await fetch(`${API_BASE}/api/auth/login`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  });

  if (!res.ok) {
    const error = await res.json();
    throw new Error(error.message || 'Login failed');
  }

  const data: LoginResponse = await res.json();
  localStorage.setItem('token', data.token);
  localStorage.setItem('user', JSON.stringify(data));
  return data;
}

// ─── Patient API ──────────────────────────────────────────────────

export async function getPatients(): Promise<Patient[]> {
  const res = await apiFetch('/api/patients');
  if (!res.ok) throw new Error('Failed to fetch patients');
  return res.json();
}

export async function getPatient(id: string): Promise<Patient> {
  const res = await apiFetch(`/api/patients/${id}`);
  if (!res.ok) throw new Error('Failed to fetch patient');
  return res.json();
}

export async function createPatient(patient: CreatePatientRequest): Promise<Patient> {
  const res = await apiFetch('/api/patients', {
    method: 'POST',
    body: JSON.stringify(patient),
  });

  if (!res.ok) {
    const error = await res.json();
    throw new Error(error.message || 'Failed to create patient');
  }

  return res.json();
}

export async function updatePatient(id: string, patient: CreatePatientRequest): Promise<Patient> {
  const res = await apiFetch(`/api/patients/${id}`, {
    method: 'PUT',
    body: JSON.stringify(patient),
  });

  if (!res.ok) {
    const error = await res.json();
    throw new Error(error.message || 'Failed to update patient');
  }

  return res.json();
}

export async function deletePatient(id: string): Promise<void> {
  const res = await apiFetch(`/api/patients/${id}`, {
    method: 'DELETE',
  });

  if (!res.ok) throw new Error('Failed to delete patient');
}

// ─── User API ──────────────────────────────────────────────────────

export interface UserDto {
  id: string;
  username: string;
  fullName: string;
  email: string;
  role: number;
  isActive: boolean;
  branches: BranchDto[];
}

export interface BranchDto {
  id: string;
  name: string;
}

export interface CreateUserRequest {
  username: string;
  password: string;
  fullName: string;
  role: number;
  branchIds: string[];
}

export async function getUsers(): Promise<UserDto[]> {
  const res = await apiFetch('/api/users');
  if (!res.ok) throw new Error('Failed to fetch users');
  return res.json();
}

export async function createUser(user: CreateUserRequest): Promise<UserDto> {
  const res = await apiFetch('/api/users', {
    method: 'POST',
    body: JSON.stringify(user),
  });

  if (!res.ok) {
    const error = await res.json();
    throw new Error(error.message || 'Failed to create user');
  }

  return res.json();
}
