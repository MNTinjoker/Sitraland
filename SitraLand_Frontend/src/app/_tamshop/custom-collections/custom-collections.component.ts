import { ChangeDetectionStrategy, ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { MainService } from 'src/app/services/main.service';
import { CartService } from 'src/app/services/cart.service';
import { UtilService } from 'src/app/services/util.service';
import { environment } from 'src/environments/environment';
@Component({standalone:false,selector:'app-custom-collections',templateUrl:'./custom-collections.component.html',styleUrls:['./custom-collections.component.css'],changeDetection:ChangeDetectionStrategy.Eager})
export class CustomCollectionsComponent implements OnInit {
 collections:any[]=[];loading=true;error=false;server=environment.url+'/images/';
 constructor(private main:MainService,private router:Router,private cart:CartService,private util:UtilService,private cdr:ChangeDetectorRef){}
 ngOnInit():void{void this.load();}
 async load():Promise<void>{this.loading=true;this.error=false;try{const r:any=await this.main.getCustomCollections().toPromise();this.collections=Array.isArray(r?.data)?r.data.filter((x:any)=>x.products?.length):[];}catch{this.collections=[];this.error=true;}finally{this.loading=false;this.cdr.markForCheck();}}
 openProduct(id:number):void{this.router.navigate(['/product-detail',id]);}
 addToCart(p:any,e:Event):void{e.stopPropagation();const stock=Math.max(0,Number(p?.count)||0);if(!stock){this.util.showNotify('این کالا در حال حاضر موجود نیست.','warning');return;}if(this.cart.addProduct(p.productId,1,stock))this.util.showNotify('محصول به سبد خرید اضافه شد.','success');else this.util.showNotify('تعداد این محصول به سقف موجودی رسیده است.','warning');}
}