import axios from 'axios';
import type { TaskItem } from './types';

const api = axios.create({ baseURL: 'http://localhost:5099' });

export async function fetchTasks(): Promise<TaskItem[]> {
  const { data } = await api.get<TaskItem[]>('/tasks');
  return data;
}

export async function addTask(description: string): Promise<TaskItem> {
  const { data } = await api.post<TaskItem>('/tasks', { description });
  return data;
}

export async function toggleTask(id: string): Promise<TaskItem> {
  const { data } = await api.put<TaskItem>(`/tasks/${id}/toggle`);
  return data;
}

export async function deleteTask(id: string): Promise<void> {
  await api.delete(`/tasks/${id}`);
}
