import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ShareModule } from 'src/app/share/share.module';
import { CustomerOrdersComponent } from './customer-orders.component';
import { CustomerOrdersRoutingModule } from './customer-orders-routing.module';

@NgModule({
  declarations: [CustomerOrdersComponent],
  imports: [CommonModule, FormsModule, ShareModule, CustomerOrdersRoutingModule]
})
export class CustomerOrdersModule {}
