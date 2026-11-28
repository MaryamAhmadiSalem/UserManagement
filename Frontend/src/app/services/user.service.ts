import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap, finalize, throwError, shareReplay } from 'rxjs';
import { jwtDecode } from 'jwt-decode';
import { Router } from '@angular/router';

@Injectable({
  providedIn: 'root',
})
export class UserService {
  http = inject(HttpClient);
  router = inject(Router);
  private apiUrl = window.runtimeConfig.apiUrl;

  private isSessionWarningShown: boolean = false;
  private isLoggingOut: boolean = false;
  private refreshRequest: Observable<IAuthToken> | null = null;
  private timerId: number | null = null;
  private idleTimerId: number | null = null;
  private idleDuration: number = 120000;

  public postUsers(createUser: ICreateUser): Observable<IUser> {
    return this.http.post<IUser>(`${this.apiUrl}/api/users`, createUser);
  }

  public getUsers(): Observable<IUser[]> {
    return this.http.get<IUser[]>(`${this.apiUrl}/api/users`);
  }

  public getUserById(targetUserId: string): Observable<IUser> {
    return this.http.get<IUser>(`${this.apiUrl}/api/users/${targetUserId}`);
  }

  public putUsers(targetUserId: string, user: IUser): Observable<IUser> {
    return this.http.put<IUser>(`${this.apiUrl}/api/users/${targetUserId}`, user);
  }

  public deleteUser(targetUserId: string): Observable<IUser> {
    return this.http.delete<IUser>(`${this.apiUrl}/api/users/${targetUserId}`);
  }

  public getUserByNationalId(nationalId: string): Observable<IUser> {
    return this.http.get<IUser>(`${this.apiUrl}/api/users/search/${nationalId}`);
  }

  public registerUser(registerInfo: IRegister): Observable<IAuthToken> {
    return this.http.post<IAuthToken>(`${this.apiUrl}/api/register/user`, registerInfo);
  }

  public loginUser(loginInfo: IRegister): Observable<IAuthToken> {
    return this.http.post<IAuthToken>(`${this.apiUrl}/api/login/user`, loginInfo);
  }

  public assignRole(assignInfo: IAssignRole): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/api/users/assign-role`, assignInfo);
  }

  public saveToken(token: IAuthToken): void {
    localStorage.setItem('accessToken', token.accessToken);
    localStorage.setItem('refreshToken', token.refreshToken);
  }

  public removeToken() {
    localStorage.removeItem('accessToken');
    localStorage.removeItem('refreshToken');
  }

  public revokeRefreshToken(): Observable<void> {
    var refreshToken = localStorage.getItem('refreshToken');
    if (refreshToken === null) return throwError(() => new Error('Refresh token not found'));
    return this.http.post<void>(`${this.apiUrl}/api/auth/logout`, { token: refreshToken });
  }

  public renewToken(): Observable<IAuthToken> {
    var refreshToken = localStorage.getItem('refreshToken');
    if (refreshToken === null || this.isLoggingOut)
      return throwError(() => new Error('Refresh token not found'));
    return this.http
      .post<IAuthToken>(`${this.apiUrl}/api/token/renewal`, { token: refreshToken })
      .pipe(
        tap((newToken) => {
          if (!this.isLoggingOut) {
            this.saveToken(newToken);
          }
        }),
      );
  }

  public getTokenRemainingTime() {
    const accessToken = localStorage.getItem('accessToken');
    if (accessToken === null) return null;
    const decoded = jwtDecode(accessToken);
    const exp = decoded.exp;
    if (exp == null) return null;
    const remainingTime = exp * 1000 - Date.now();
    if (remainingTime <= 0) return 0;
    return remainingTime;
  }

  public checkTokenExpiration(): void {
    if (this.isLoggingOut) return;
    if (this.timerId != null) clearTimeout(this.timerId);

    const remainingTime = this.getTokenRemainingTime();
    if (remainingTime === null) return;

    if (remainingTime <= 60000) {
      this.refreshSession(() => this.checkTokenExpiration());
      return;
    }
    this.timerId = setTimeout(() => this.checkTokenExpiration(), remainingTime - 60000);
  }

  public getTokenRole(): string | null {
    var accessToken = localStorage.getItem('accessToken');
    if (accessToken === null) return null;
    const decoded = jwtDecode<IUserToken>(accessToken);
    const role = decoded['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];
    return role ?? null;
  }

  public isManager(): boolean {
    var role = this.getTokenRole();
    if (role === 'Manager') return true;
    return false;
  }

  public resetIdleTimer() {
    if (this.isLoggingOut) return;
    if (this.idleTimerId != null) clearTimeout(this.idleTimerId);
    this.idleTimerId = null;
    var accessToken = localStorage.getItem('accessToken');
    if (accessToken === null) return;
    this.idleTimerId = setTimeout(() => this.handleIdleWarning(), this.idleDuration);
  }

  private handleIdleWarning(): void {
    if (
      this.isSessionWarningShown ||
      this.isLoggingOut ||
      localStorage.getItem('accessToken') === null
    )
      return;
    this.isSessionWarningShown = true;
    clearTimeout(this.idleTimerId!);
    this.idleTimerId = null;
    const result = confirm(
      'Your session is about to end. Would you like to continue using your account?',
    );
    if (result) {
      clearTimeout(this.timerId!);

      this.refreshSession(() => {
        if (this.isLoggingOut || localStorage.getItem('accessToken') === null) return;

        this.isSessionWarningShown = false;
        this.resetIdleTimer();
        this.checkTokenExpiration();
      });
    } else this.logoutSession();
  }

  public logoutSession(): void {
    if (this.isLoggingOut) return;

    clearTimeout(this.timerId!);
    clearTimeout(this.idleTimerId!);

    this.timerId = null;
    this.idleTimerId = null;
    this.isLoggingOut = true;

    this.revokeRefreshToken()
      .pipe(finalize(() => this.finishLogout()))
      .subscribe();
  }

  private finishLogout(): void {
    clearTimeout(this.timerId!);
    clearTimeout(this.idleTimerId!);

    this.timerId = null;
    this.idleTimerId = null;

    this.removeToken();
    this.isSessionWarningShown = false;
    this.isLoggingOut = false;

    this.router.navigate(['/register']);
  }

  private refreshSession(onSuccess: () => void): void {
    if (this.refreshRequest === null) {
      this.refreshRequest = this.renewToken().pipe(
        finalize(() => {
          this.refreshRequest = null;
        }),
        shareReplay(1),
      );
    }
    this.refreshRequest.subscribe({
      complete: () => onSuccess(),
      error: () => this.logoutSession(),
    });
  }
}
