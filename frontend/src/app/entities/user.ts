import {Role} from "./role";

/** Ligne de la page d'administration (GET /api/User). */
export interface AdminUser {
  id: number;
  username: string;
  name: string;
  email: string;
  createdAt: string;
  status: 'pending' | 'active' | 'blocked';
  isAdmin: boolean;
  isSelf: boolean;
}

export interface User {
  id?: number;
  username: string;
  password: string;
  name?: string;
  email?: string;
  token?: string;
  roles?: Role[];
  createdAt?: Date;
  lastLoggedIn?: Date;
  avatar?: Uint8Array;
  avatarBase64?: string;
}
