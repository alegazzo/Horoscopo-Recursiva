export interface UserDto {
  id: string;
  username: string;
  email: string;
  birthDate: string;
  zodiacSign: string;
}

export interface DashboardDto {
  username: string;
  zodiacSign: string;
  daysUntilBirthday: number;
  horoscope: string;
  date: string;
}

export interface TokenDto {
  accessToken: string;
  expiresAt: string;
  user: UserDto;
}

export interface RegisterRequest {
  username: string;
  email: string;
  birthDate: string;
  password: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface UpdateProfileRequest {
  email: string;
  birthDate: string;
  currentPassword?: string;
  newPassword?: string;
}
