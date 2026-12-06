import { NgModule } from '@angular/core';
import { CustomCollectionsModule } from '../custom-collections/custom-collections.module';
import { CommonModule } from '@angular/common';
import { homeRoutingModule } from './home-routing.module';
import { homeComponent } from './home.component';
import { FormsModule } from '@angular/forms';
import { ShareModule } from 'src/app/share/share.module';
import { ProductCarouselModule } from './product-carousel/product-carousel.module';


@NgModule({
  declarations: [
    homeComponent,
  ],
  imports: [
    CommonModule,
    CustomCollectionsModule,
    homeRoutingModule,
    FormsModule,
    ShareModule,
    ProductCarouselModule
  ]
})
export class homeModule { }
