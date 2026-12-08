/* SitraLand UI Redesign v2 – تک‌فایل (CSS + بخش‌های صفحه اصلی)
   این طرح، طرح اصلی و همیشگی سایت است؛ دکمه روشن/خاموش و حالت «طرح عادی» حذف شده‌اند.
   نصب: این فایل در src/assets/ است و در index.html با
   <script src="assets/sl-redesign.js" defer></script> بارگذاری می‌شود. */
(function(){
function boot(){
/* SitraLand v2 is the only design of the site: the classes are always on. */
(function () {
  var OLD_CLASS = 'sitra-redesign-preview';
  // Keys of the old preview builds; a stale "off" value must not come back.
  localStorage.removeItem('sl-v2');
  localStorage.removeItem(OLD_CLASS);

  function apply() {
    document.body.classList.add('sl-v2');
    document.body.classList.remove(OLD_CLASS);
  }

  // Angular can rewrite the body classes, so the theme is applied again.
  new MutationObserver(function () {
    if (!document.body.classList.contains('sl-v2') ||
        document.body.classList.contains(OLD_CLASS)) apply();
  }).observe(document.body, { attributes: true, attributeFilter: ['class'] });
  apply();
})();



  }
  if(document.body)boot();else document.addEventListener('DOMContentLoaded',boot);
})();

/* SitraLand – consistent button label contrast in every interaction state */
(function(){
  var css = `
    html body.sl-v2 :where(
      .btn-primary,.btn-danger,.btn-success,.btn-info,
      .btn-accent,.btn-hero,.navbar-search .btn,
      .product-card-footer .btn,.product-card-footer button,
      .admin-toolbar .btn-primary,
      .p-button:not(.p-button-text):not(.p-button-link),
      .drop .cont .browse
    ),
    html body.sl-v2 :where(
      .btn-primary,.btn-danger,.btn-success,.btn-info,
      .btn-accent,.btn-hero,.navbar-search .btn,
      .product-card-footer .btn,.product-card-footer button,
      .admin-toolbar .btn-primary,
      .p-button:not(.p-button-text):not(.p-button-link),
      .drop .cont .browse
    ):is(:hover,:focus,:focus-visible,:active,.active,[aria-pressed="true"]) {
      color:#fff !important;
      -webkit-text-fill-color:#fff !important;
    }
    html body.sl-v2 :where(
      .btn-outline-primary,.btn-outline-danger,
      .p-button-outlined,.category-filter-button
    ):is(:hover,:focus,:focus-visible,:active,.active,[aria-pressed="true"]),
    html body.sl-v2 :where(
      .category-filter-button.active,
      .category-filter-button[aria-pressed="true"]
    ) {
      color:#fff !important;
      -webkit-text-fill-color:#fff !important;
    }
    html body.sl-v2 :where(
      .btn-light,.btn-secondary,.btn-link,
      .quantity-control button,.add-remove-box .btn,
      .p-button-text,.p-button-link,
      .p-carousel .p-button
    ) {
      color:#23495c !important;
      -webkit-text-fill-color:#23495c !important;
    }
    html body.sl-v2 :where(
      .btn-light,.btn-secondary,.btn-link,
      .quantity-control button,.add-remove-box .btn,
      .p-button-text,.p-button-link,
      .p-carousel .p-button
    ):is(:hover,:focus,:focus-visible,:active,.active,[aria-pressed="true"]) {
      color:#173746 !important;
      -webkit-text-fill-color:#173746 !important;
    }
    html body.sl-v2 :where(.btn,.p-button,button,[role="button"]) > :where(span,i,svg,strong,b) {
      color:inherit !important;
      -webkit-text-fill-color:inherit !important;
    }
  `;
  var style=document.createElement('style');
  style.id='sl-button-label-contrast';
  style.textContent=css;
  (document.head||document.documentElement).appendChild(style);
})();
