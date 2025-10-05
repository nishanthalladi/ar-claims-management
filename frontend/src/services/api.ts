import axios, { type AxiosInstance } from 'axios';

// API base URL from environment variable
const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5000/api';

// Create axios instance
const apiClient: AxiosInstance = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Add request interceptor to include auth token and tenant context
apiClient.interceptors.request.use((config) => {
  // Get JWT token from localStorage
  const token = localStorage.getItem('auth_token');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }

  // For local development, add X-Tenant-Id header (Lincare tenant)
  // In production, tenant context is handled by subdomain in the backend middleware
  config.headers['X-Tenant-Id'] = '58A0BB25-4C06-4E2C-B5C8-8DA136FFB25C';

  return config;
});

// Add response interceptor for error handling
apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      // Unauthorized - redirect to login
      localStorage.removeItem('auth_token');
      window.location.href = '/login';
    }
    return Promise.reject(error);
  }
);

// Types
export interface Task {
  id: string;
  tenantId: string;
  claimStatus: string;
  priority: string;
  escalated: boolean;
  escalatedAt?: string;
  escalationJustification?: string;
  assignedTo?: string;
  createdAt: string;
  updatedAt: string;
  resolutionCategory?: string;
  notes?: string;
  invoiceNumber: string;
  invoiceDate: string;
  accountNumber?: string;
  customerName?: string;
  payorCode?: string;
  balanceDue?: number;
  // ... other fields
}

export interface TaskListResponse {
  tasks: Task[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
}

export interface TaskUpdateRequest {
  claimStatus?: string;
  priority?: string;
  assignedTo?: string;
  resolutionCategory?: string;
  notes?: string;
}

export interface TimeEntry {
  id: string;
  claimLineTaskId: string;
  userId: string;
  durationSeconds: number;
  type: string;
  notes?: string;
  createdAt: string;
}

export interface FileUploadStatus {
  id: string;
  fileName: string;
  status: string;
  totalRecords?: number;
  successfulRecords?: number;
  failedRecords?: number;
  uploadedAt: string;
  processedAt?: string;
  errorDetails?: string;
}

// API Methods

// File Ingestion
export const uploadFile = async (file: File): Promise<{ fileUploadId: string }> => {
  const formData = new FormData();
  formData.append('file', file);

  const response = await apiClient.post('/uploads', formData, {
    headers: {
      'Content-Type': 'multipart/form-data',
    },
  });

  return response.data;
};

export const getFileUploadStatus = async (id: string): Promise<FileUploadStatus> => {
  const response = await apiClient.get(`/uploads/${id}/status`);
  return response.data;
};

// Task Management
export const getTasks = async (params: {
  status?: string;
  assignedTo?: string;
  priority?: string;
  payorCode?: string;
  invoiceDateFrom?: string;
  invoiceDateTo?: string;
  pageNumber?: number;
  pageSize?: number;
}): Promise<TaskListResponse> => {
  const response = await apiClient.get('/tasks', { params });
  return response.data;
};

export const getTask = async (id: string): Promise<Task> => {
  const response = await apiClient.get(`/tasks/${id}`);
  return response.data;
};

export const getMyTasks = async (params: {
  pageNumber?: number;
  pageSize?: number;
}): Promise<TaskListResponse> => {
  const response = await apiClient.get('/tasks/my-tasks', { params });
  return response.data;
};

export const updateTask = async (id: string, data: TaskUpdateRequest): Promise<Task> => {
  const response = await apiClient.patch(`/tasks/${id}`, data);
  return response.data;
};

export const bulkUpdateTasks = async (taskIds: string[], newStatus: string): Promise<{ updatedCount: number }> => {
  const response = await apiClient.post('/tasks/bulk-update', { taskIds, newStatus });
  return response.data;
};

// Activity Logging
export const addTimeEntry = async (
  taskId: string,
  data: { durationSeconds: number; type: string; notes?: string }
): Promise<TimeEntry> => {
  const response = await apiClient.post(`/tasks/${taskId}/time-entries`, data);
  return response.data;
};

export const getTimeEntries = async (taskId: string): Promise<TimeEntry[]> => {
  const response = await apiClient.get(`/tasks/${taskId}/time-entries`);
  return response.data;
};

export const addComment = async (taskId: string, comment: string): Promise<void> => {
  await apiClient.post(`/tasks/${taskId}/comments`, { comment });
};

export const getAuditTrail = async (taskId: string): Promise<any[]> => {
  const response = await apiClient.get(`/tasks/${taskId}/audit-trail`);
  return response.data;
};

// Escalations
export const escalateTask = async (taskId: string, justification: string): Promise<void> => {
  await apiClient.post(`/tasks/${taskId}/escalate`, { justification });
};

export const deEscalateTask = async (taskId: string): Promise<void> => {
  await apiClient.delete(`/tasks/${taskId}/escalate`);
};

export const getEscalatedTasks = async (): Promise<Task[]> => {
  const response = await apiClient.get('/escalations');
  return response.data.tasks;
};

export default apiClient;
