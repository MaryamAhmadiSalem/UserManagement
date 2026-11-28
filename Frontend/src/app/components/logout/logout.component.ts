import { Component, inject } from '@angular/core';
import { UserService } from '../../services/user.service';

@Component({
  imports: [],
  selector: 'app-logout',
  styleUrl: './logout.component.css',
  templateUrl: './logout.component.html',
})
export class Logout {
  private services = inject(UserService);

  public logout(): void {
    this.services.logoutSession();
  }
}
