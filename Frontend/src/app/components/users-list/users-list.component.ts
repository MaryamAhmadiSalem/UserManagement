import { Component, inject, signal } from '@angular/core';
import { UserService } from '../../services/user.service';
import { MatTableModule } from '@angular/material/table';
import { LucidePen, LucideTrash, LucideUserCog } from '@lucide/angular';
import { Router } from '@angular/router';
import { Header } from '../header/header.component';
import { AsyncPipe } from '@angular/common';
import { Notification } from '../../services/notification';

@Component({
  imports: [MatTableModule, LucidePen, LucideTrash, LucideUserCog, Header, AsyncPipe],
  selector: 'app-users-list',
  styleUrl: './users-list.component.css',
  templateUrl: './users-list.component.html',
})
export class UsersList {
  private userService = inject(UserService);
  private router = inject(Router);
  private notificationService = inject(Notification);
  userList = signal<IUser[]>([]);
  isManager = signal<boolean>(false);

  displayedColumns = [
    'action',
    'role',
    'education',
    'job',
    'dateOfBirth',
    'nationalId',
    'lastName',
    'firstName',
    'row',
  ];
  // public users$ = this.userService.getUsers();

  ngOnInit() {
    this.readUsers();
    this.roleAssignment();
  }
  public readUsers(): void {
    this.userService.getUsers().subscribe({
      next: (response) => this.userList.set(response),
      error: () =>
        this.notificationService.showNotification(
          'To view your information, search using your National ID number.',
        ),
    });
  }
  public editUser(targetUserId: string): void {
    this.router.navigate(['/mainlayout/createuser', targetUserId]);
  }
  public deleteUsers(targetUserId: string): void {
    if (confirm('Are you sure you want to delete the user?')) this.handleDelete(targetUserId);
  }
  public assignRole(targetUserId: string): void {
    this.router.navigate(['/mainlayout/assignmentrole', targetUserId]);
  }
  public searchUsers(nationalId: string) {
    if (nationalId.trim()) this.handleSearch(nationalId);
    else this.readUsers();
  }
  private handleDelete(targetUserId: string) {
    this.userService.deleteUser(targetUserId).subscribe({
      next: () => {
        this.userList.update((users) => users.filter((user) => user.id != targetUserId));
        this.notificationService.showNotification('User successfully deleted.');
      },
      error: (err) => {
        if (err.status === 403)
          this.notificationService.showNotification(
            'You cannot delete information that does not belong to your account.',
          );
      },
    });
  }
  private handleSearch(nationalId: string) {
    this.userService.getUserByNationalId(nationalId).subscribe({
      next: (response) => this.userList.set([response]),
      error: (error) => {
        if (error.status === 404)
          this.notificationService.showNotification('No user with this national ID was found.');
        if (error.status === 403)
          this.notificationService.showNotification(
            'You cannot view information that does not belong to you.',
          );
      },
    });
  }
  public roleAssignment() {
    this.isManager.set(this.userService.isManager());
  }
}
