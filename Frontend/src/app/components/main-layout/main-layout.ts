import { Component, inject, HostListener } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Sidebar } from '../sidebar/sidebar.component';
import { UserService } from '../../services/user.service';

@Component({
  imports: [RouterOutlet, Sidebar],
  selector: 'app-main-layout',
  styleUrl: './main-layout.css',
  templateUrl: './main-layout.html',
})
export class MainLayout {
  private service = inject(UserService);
  ngOnInit() {
    this.service.checkTokenExpiration();
    this.service.resetIdleTimer();
  }
  @HostListener('document:click')
  onclick() {
    this.service.resetIdleTimer();
  }
  @HostListener('document:mousemove')
  onMouseMoved() {
    this.service.resetIdleTimer();
  }
  @HostListener('document:keydown')
  onKeyDown() {
    this.service.resetIdleTimer();
  }
  @HostListener('document:scroll')
  onScrolled() {
    this.service.resetIdleTimer();
  }
  @HostListener('document:touchstart')
  onTouched() {
    this.service.resetIdleTimer();
  }
}
