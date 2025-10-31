import { createContext, useContext, useEffect, useState } from 'react';
import api from './api';

type AuthContextType = {
  token: string | null;
  username: string | null;
  login: (username: string, password: string) => Promise<void>;
  register: (username: string, password: string) => Promise<void>;
  logout: () => void;
};

const AuthContext = createContext<AuthContextType | undefined>(undefined);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [token, setToken] = useState<string | null>(localStorage.getItem('token'));
  const [username, setUsername] = useState<string | null>(localStorage.getItem('username'));

  function setAuth(token: string, username: string) {
    setToken(token);
    setUsername(username);
    localStorage.setItem('token', token);
    localStorage.setItem('username', username);
  }

  async function login(username: string, password: string) {
    const { data } = await api.post<{ token: string; username: string }>("/auth/login", { username, password });
    setAuth(data.token, data.username);
  }

  async function register(username: string, password: string) {
    const { data } = await api.post<{ token: string; username: string }>("/auth/register", { username, password });
    setAuth(data.token, data.username);
  }

  function logout() {
    setToken(null);
    setUsername(null);
    localStorage.removeItem('token');
    localStorage.removeItem('username');
  }

  const value: AuthContextType = { token, username, login, register, logout };
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
