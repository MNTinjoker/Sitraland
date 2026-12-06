/* SitraLand UI Redesign v2 – تک‌فایل (CSS + بخش‌های صفحه اصلی)
   این طرح، طرح اصلی و همیشگی سایت است؛ دکمه روشن/خاموش و حالت «طرح عادی» حذف شده‌اند.
   نصب: این فایل در src/assets/ است و در index.html با
   <script src="assets/sl-redesign.js" defer></script> بارگذاری می‌شود. */
(function(){
  var s=document.createElement('style');s.id='sl-v2-css';
  s.textContent=`/* =========================================================
   Sitraland – UI Redesign v2
   فعال می‌شود وقتی <body class="sl-v2"> باشد.
   ========================================================= */
body.sl-v2{
  --sl-primary:#356b82; --sl-primary-d:#23495c; --sl-primary-l:#e8f1f5;
  --sl-accent:#78a9bb;  --sl-accent-d:#4f8297;
  --sl-ink:#14212b; --sl-muted:#64748b; --sl-line:#e5eaf0;
  --sl-bg:#f4f7fa; --sl-card:#fff;
  --sl-r:18px; --sl-r-sm:12px;
  --sl-sh:0 1px 2px rgba(15,35,50,.05),0 8px 24px -8px rgba(15,35,50,.12);
  --sl-sh-lg:0 2px 4px rgba(15,35,50,.06),0 18px 40px -12px rgba(53,107,130,.28);
  background:var(--sl-bg)!important; color:var(--sl-ink);
}
html body.sl-v2.sl-v2 .sitra-app-shell{background:
  radial-gradient(900px 400px at 85% -80px,rgba(53,107,130,.10),transparent 70%),
  radial-gradient(700px 360px at 5% 0,rgba(120,169,187,.08),transparent 70%),var(--sl-bg)!important}
html body.sl-v2.sl-v2 .redesign-preview-toggle{display:none!important}

/* ---------- Navbar ---------- */
html body.sl-v2.sl-v2 .navContainer{background:rgba(255,255,255,.82)!important;backdrop-filter:saturate(1.6) blur(14px);
  border-bottom:1px solid var(--sl-line)!important;box-shadow:0 6px 24px -14px rgba(15,35,50,.25)!important}
html body.sl-v2.sl-v2 .nav-inner{max-width:1280px;margin:0 auto}
html body.sl-v2.sl-v2 .nav-logo{border-radius:50%!important;border:2px solid #fff;box-shadow:0 4px 14px rgba(53,107,130,.3)}
html body.sl-v2.sl-v2 .navbar-search .form-control{background:#eef2f6!important;border:1px solid transparent!important;border-radius:999px!important;
  padding-inline:1.1rem;transition:.2s}
html body.sl-v2.sl-v2 .navbar-search .form-control:focus{background:#fff!important;border-color:var(--sl-primary)!important;box-shadow:0 0 0 4px rgba(53,107,130,.15)!important}
html body.sl-v2.sl-v2 .navbar-search .btn{background:linear-gradient(135deg,var(--sl-primary),var(--sl-primary-d))!important;border:0!important;border-radius:50%!important;
  box-shadow:0 6px 14px -4px rgba(53,107,130,.6)}
html body.sl-v2.sl-v2 .nav-action{border-radius:12px!important;padding:.45rem .7rem!important;color:var(--sl-ink)!important;transition:.2s}
html body.sl-v2.sl-v2 .nav-action:hover{background:var(--sl-primary-l)!important;color:var(--sl-primary-d)!important}
html body.sl-v2.sl-v2 .nav-basket .badge{background:var(--sl-accent)!important}

/* ---------- Hero ---------- */
html body.sl-v2.sl-v2 .hero{border-radius:26px!important;overflow:hidden;box-shadow:var(--sl-sh-lg);border:0!important;
  background:linear-gradient(120deg,#23495c 0%,#356b82 55%,#5b91a5 100%)!important}
html body.sl-v2.sl-v2 .hero-media{opacity:.95}
html body.sl-v2.sl-v2 .hero-title{font-weight:800;letter-spacing:-.01em;text-shadow:0 2px 12px rgba(0,0,0,.25)}
html body.sl-v2.sl-v2 .hero-subtitle{opacity:.92}
html body.sl-v2.sl-v2 .btn-accent,html body.sl-v2.sl-v2 .btn-hero{background:linear-gradient(135deg,var(--sl-accent),var(--sl-accent-d))!important;color:#fff!important;border:0!important;
  border-radius:999px!important;padding:.6rem 1.4rem!important;font-weight:700;box-shadow:0 10px 22px -8px rgba(217,119,6,.7);transition:.2s}
html body.sl-v2.sl-v2 .btn-accent:hover,html body.sl-v2.sl-v2 .btn-hero:hover{transform:translateY(-2px);box-shadow:0 14px 26px -8px rgba(217,119,6,.8)}
html body.sl-v2.sl-v2 .btn-hero-ghost{background:rgba(255,255,255,.12)!important;border:1px solid rgba(255,255,255,.55)!important;color:#fff!important;
  border-radius:999px!important;backdrop-filter:blur(6px);box-shadow:none!important}

/* ---------- Section titles ---------- */
html body.sl-v2.sl-v2 .title-text{font-weight:800;font-size:1.15rem;color:var(--sl-ink);display:flex;align-items:center;gap:.6rem}
html body.sl-v2.sl-v2 .title-text::before{content:"";width:6px;height:22px;border-radius:4px;background:linear-gradient(var(--sl-accent),var(--sl-primary))}

/* ---------- Categories ---------- */
html body.sl-v2.sl-v2 .container-category{background:var(--sl-card)!important;border-radius:var(--sl-r)!important;border:1px solid var(--sl-line)!important;box-shadow:var(--sl-sh)!important}
html body.sl-v2.sl-v2 .option-category{border-radius:16px;padding:.7rem .5rem;transition:.25s;cursor:pointer}
html body.sl-v2.sl-v2 .option-category:hover{background:var(--sl-primary-l);transform:translateY(-4px)}
html body.sl-v2.sl-v2 .img-category{filter:drop-shadow(0 6px 8px rgba(53,107,130,.25))}

/* ---------- Product cards ---------- */
html body.sl-v2.sl-v2 .container-carousel{background:var(--sl-card)!important;border-radius:22px!important;border:1px solid var(--sl-line)!important;box-shadow:var(--sl-sh)!important}
html body.sl-v2.sl-v2 .product-card{background:var(--sl-card)!important;border:1px solid var(--sl-line)!important;border-radius:var(--sl-r)!important;overflow:hidden;
  box-shadow:var(--sl-sh)!important;transition:transform .25s,box-shadow .25s,border-color .25s}
html body.sl-v2.sl-v2 .product-card:hover{transform:translateY(-6px);box-shadow:var(--sl-sh-lg)!important;border-color:rgba(53,107,130,.35)!important}
html body.sl-v2.sl-v2 .product-card-media{background:linear-gradient(160deg,#eef6f8,#f8fafc)!important;overflow:hidden}
html body.sl-v2.sl-v2 .product-card-media img{transition:transform .5s}
html body.sl-v2.sl-v2 .product-card:hover .product-card-media img{transform:scale(1.07)}
html body.sl-v2.sl-v2 .product-card-name{font-weight:700;color:var(--sl-ink)}
html body.sl-v2.sl-v2 .stock-badge{border-radius:999px!important;font-weight:600;background:rgba(16,185,129,.95)!important;box-shadow:0 4px 10px -3px rgba(16,185,129,.6)}
html body.sl-v2.sl-v2 .product-card-flag{background:#fff7e6!important;color:var(--sl-accent-d)!important;border-radius:10px!important}
html body.sl-v2.sl-v2 .product-card-footer .btn,html body.sl-v2.sl-v2 .product-card-footer button{background:linear-gradient(135deg,var(--sl-primary),var(--sl-primary-d))!important;
  color:#fff!important;border:0!important;border-radius:12px!important;box-shadow:0 8px 16px -6px rgba(53,107,130,.7);transition:.2s}
html body.sl-v2.sl-v2 .product-card-footer .btn:hover,html body.sl-v2.sl-v2 .product-card-footer button:hover{transform:scale(1.08)}
html body.sl-v2.sl-v2 .p-carousel .p-button{background:#fff!important;color:var(--sl-primary)!important;border:1px solid var(--sl-line)!important;box-shadow:var(--sl-sh)}

/* ---------- Generic buttons / inputs ---------- */
html body.sl-v2.sl-v2 .btn{border-radius:12px!important;font-weight:600;transition:.2s}
html body.sl-v2.sl-v2 .btn-primary{background:linear-gradient(135deg,var(--sl-primary),var(--sl-primary-d))!important;border:0!important;box-shadow:0 8px 18px -8px rgba(53,107,130,.7)}
html body.sl-v2.sl-v2 .btn-primary:hover{transform:translateY(-1px)}
html body.sl-v2.sl-v2 .btn-outline-primary{color:var(--sl-primary)!important;border:1px solid rgba(53,107,130,.4)!important;background:#fff!important}
html body.sl-v2.sl-v2 .btn-outline-primary:hover{background:var(--sl-primary)!important;color:#fff!important}
html body.sl-v2.sl-v2 .btn-outline-danger{border-radius:12px!important}
html body.sl-v2.sl-v2 .form-control,html body.sl-v2.sl-v2 .form-select,html body.sl-v2.sl-v2 .p-inputtext,html body.sl-v2.sl-v2 .p-select,html body.sl-v2.sl-v2 .p-dropdown,html body.sl-v2.sl-v2 textarea{
  border:1px solid var(--sl-line)!important;border-radius:var(--sl-r-sm)!important;background:#fff!important;min-height:42px;transition:.2s}
html body.sl-v2.sl-v2 .form-control:focus,html body.sl-v2.sl-v2 .form-select:focus,html body.sl-v2.sl-v2 .p-inputtext:focus,html body.sl-v2.sl-v2 textarea:focus{
  border-color:var(--sl-primary)!important;box-shadow:0 0 0 4px rgba(53,107,130,.14)!important;outline:0}
html body.sl-v2.sl-v2 label{font-weight:600;color:#334155;font-size:.85rem}

/* ---------- Admin ---------- */
html body.sl-v2.sl-v2 .appContainer,html body.sl-v2.sl-v2 .appUserContainer{max-width:1280px;margin-inline:auto;padding-inline:1rem}
html body.sl-v2.sl-v2 .admin-toolbar{background:var(--sl-card)!important;border:1px solid var(--sl-line)!important;border-radius:var(--sl-r)!important;box-shadow:var(--sl-sh);padding:.6rem 1rem}
html body.sl-v2.sl-v2 .admin-page-header{background:var(--sl-card);border:1px solid var(--sl-line);border-radius:var(--sl-r);box-shadow:var(--sl-sh);padding:.9rem 1.1rem;margin-bottom:1rem}
html body.sl-v2.sl-v2 .admin-page-header h1,html body.sl-v2.sl-v2 .admin-page-header h2,html body.sl-v2.sl-v2 .admin-page-header h3,html body.sl-v2.sl-v2 .admin-page-header h4,html body.sl-v2.sl-v2 .admin-page-header h5,html body.sl-v2.sl-v2 .admin-page-header h6{font-weight:800}
html body.sl-v2.sl-v2 .admin-page-icon{background:linear-gradient(135deg,var(--sl-primary),var(--sl-primary-d))!important;color:#fff!important;border-radius:14px!important;
  width:34px;height:34px;display:inline-flex!important;align-items:center;justify-content:center;
  box-shadow:0 8px 16px -6px rgba(53,107,130,.7)}
/* The helper classes are hidden in the base design and only belong to v2. */
html body.sl-v2.sl-v2 .preview-only{display:block!important}
html body.sl-v2.sl-v2 .preview-only-inline{display:inline-flex!important;align-items:center;justify-content:center}

/* ---------- Tables (PrimeNG) ---------- */
html body.sl-v2.sl-v2 .p-datatable{background:var(--sl-card);border:1px solid var(--sl-line);border-radius:var(--sl-r);box-shadow:var(--sl-sh);overflow:hidden}
html body.sl-v2.sl-v2 .p-datatable-thead>tr>th{background-image:none!important;background-color:#eaf1f5!important;color:#0f3d4c!important;font-weight:800;font-size:.82rem;
  border:0!important;border-bottom:1px solid var(--sl-line)!important;padding:.9rem .8rem!important}
html body.sl-v2.sl-v2 .p-datatable-tbody>tr>td{border:0!important;border-bottom:1px solid #eef2f6!important;padding:.75rem .8rem!important;vertical-align:middle;background:transparent!important}
html body.sl-v2.sl-v2 .p-datatable-tbody>tr:nth-child(even)>td{background:#fafcfd!important}
html body.sl-v2.sl-v2 .p-datatable-tbody>tr{transition:.15s}
html body.sl-v2.sl-v2 .p-datatable-tbody>tr:hover>td{background:var(--sl-primary-l)!important}
html body.sl-v2.sl-v2 .image-fallback,html body.sl-v2.sl-v2 .p-datatable td img{border-radius:12px!important;object-fit:cover}
html body.sl-v2.sl-v2 .p-paginator{background:transparent!important;border:0!important;padding:1rem!important}
html body.sl-v2.sl-v2 .p-paginator-page,html body.sl-v2.sl-v2 .p-paginator button{border-radius:10px!important;min-width:36px;height:36px}
html body.sl-v2.sl-v2 .p-paginator-page.p-paginator-page-selected{background:var(--sl-primary)!important;color:#fff!important}

/* ---------- Cards / panels generic ---------- */
html body.sl-v2.sl-v2 .card,html body.sl-v2.sl-v2 .shadow{border-radius:var(--sl-r)!important;border:1px solid var(--sl-line)!important;box-shadow:var(--sl-sh)!important}
html body.sl-v2.sl-v2 .p-tabs,html body.sl-v2.sl-v2 .p-tablist-tab-list{border-radius:14px}
html body.sl-v2.sl-v2 .p-dialog{border-radius:22px!important;overflow:hidden;box-shadow:0 30px 80px -20px rgba(15,35,50,.45)!important}
html body.sl-v2.sl-v2 .p-editor-container,html body.sl-v2.sl-v2 .ql-container,html body.sl-v2.sl-v2 .ql-toolbar{border-color:var(--sl-line)!important}
html body.sl-v2.sl-v2 .ql-toolbar{border-radius:12px 12px 0 0;background:#f8fafc}
html body.sl-v2.sl-v2 .ql-container{border-radius:0 0 12px 12px;background:#fff}

/* ---------- Footer ---------- */
html body.sl-v2.sl-v2 .footer-container{background:linear-gradient(135deg,#0b3b4a,#356b82)!important;color:#fff!important;border:0!important;
  border-radius:26px 26px 0 0!important;margin-top:2rem}
html body.sl-v2.sl-v2 .option-card{background:rgba(255,255,255,.08)!important;border:1px solid rgba(255,255,255,.18)!important;border-radius:var(--sl-r)!important;backdrop-filter:blur(6px);transition:.25s}
html body.sl-v2.sl-v2 .option-card:hover{background:rgba(255,255,255,.16)!important;transform:translateY(-4px)}
html body.sl-v2.sl-v2 .footer-phone{color:#fff!important;font-weight:700}

/* ---------- Floating contact buttons ---------- */
html body.sl-v2.sl-v2 .fa-phone{filter:none}
html body.sl-v2.sl-v2 .floating-contact a{box-shadow:0 10px 24px -6px rgba(0,0,0,.35)!important}

/* ---------- Mobile bottom tabs ---------- */
@media(max-width:767px){
  html body.sl-v2.sl-v2 .bottom-tabs{left:12px!important;right:12px!important;bottom:calc(10px + env(safe-area-inset-bottom))!important;border-radius:22px!important;
    background:rgba(255,255,255,.9)!important;backdrop-filter:blur(14px);border:1px solid var(--sl-line)!important;box-shadow:0 18px 40px -12px rgba(15,35,50,.4)!important}
  html body.sl-v2.sl-v2 .bottom-tabs a.active{color:var(--sl-primary)!important;background:var(--sl-primary-l);border-radius:16px}
  html body.sl-v2.sl-v2 .hero{border-radius:20px!important}
}

/* ---------- Scrollbar + selection ---------- */
html body.sl-v2.sl-v2 ::selection{background:rgba(53,107,130,.25)}
html body.sl-v2.sl-v2 ::-webkit-scrollbar{width:10px;height:10px}
html body.sl-v2.sl-v2 ::-webkit-scrollbar-thumb{background:#c3d3dc;border-radius:10px;border:2px solid var(--sl-bg)}

/* =========================================================
   Scrollbar / selection helpers above; the theme is always on.
   ========================================================= */

/* ---------- Layout fix: compact navbar + admin toolbar below it ---------- */
html body.sl-v2.sl-v2 .nav-logo,html body.sl-v2.sl-v2 .nav-brand{width:54px!important;height:54px!important}
html body.sl-v2.sl-v2 .navContainer{padding:.5rem 20px!important}
html body.sl-v2.sl-v2 .nav-inner{height:54px!important;align-items:center}
@media(max-width:767px){html body.sl-v2.sl-v2 .nav-inner{height:auto!important;align-items:center}}
html body.sl-v2.sl-v2 .admin-toolbar{top:var(--sitra-nav-height,70px)!important;background:rgba(255,255,255,.9)!important;backdrop-filter:blur(12px);
  border-radius:0 0 18px 18px!important;border-top:0!important;max-width:1280px;margin:var(--sitra-nav-height,70px) auto 0;left:0;right:0;width:auto!important}
html body.sl-v2.sl-v2 .appContainer{padding-top:.75rem!important}
html body.sl-v2.sl-v2 .appUserContainer{padding-top:calc(var(--sitra-nav-height,5.6rem) + 1.2rem)!important}
html body.sl-v2.sl-v2 .admin-toolbar .btn-primary,html body.sl-v2.sl-v2 .admin-toolbar .active,html body.sl-v2.sl-v2 .admin-toolbar .btn-primary *{color:#fff!important}

/* ================= v2.1: footer کوچک + بخش‌های بیشتر + جزئیات ================= */
html body.sl-v2.sl-v2 .footer-container{margin-top:1.5rem!important;padding:1rem 1.2rem!important;border-radius:22px 22px 0 0!important;
  display:flex;flex-wrap:wrap;align-items:center;gap:.8rem 1.5rem}
html body.sl-v2.sl-v2 .footer-container>*{margin:0!important;padding:0!important;border:0!important}
html body.sl-v2.sl-v2 .optionofsitra{display:flex!important;flex:1 1 100%;gap:.6rem;justify-content:space-between}
html body.sl-v2.sl-v2 .option-card{flex:1;display:flex!important;flex-direction:row!important;align-items:center;justify-content:center;gap:.5rem;padding:.45rem .6rem!important}
html body.sl-v2.sl-v2 .img-option{width:26px!important;height:26px!important;margin:0!important}
html body.sl-v2.sl-v2 .img-text{margin:0!important;font-size:.75rem!important}
html body.sl-v2.sl-v2 .footer-container h6{font-size:.85rem;opacity:.85}
html body.sl-v2.sl-v2 .footer-container a{font-size:.8rem}
html body.sl-v2.sl-v2 .footer-contact{padding:.3rem .5rem!important;background:transparent!important}
html body.sl-v2.sl-v2 .footer-container [class*="col-"]{width:auto!important}
html body.sl-v2.sl-v2 .footer-container ul{margin:0;padding:0;list-style:none;display:flex;gap:.9rem;flex-wrap:wrap}
@media(max-width:767px){html body.sl-v2.sl-v2 .optionofsitra{flex-wrap:wrap}html body.sl-v2.sl-v2 .option-card{flex:1 1 45%}}

/* trust strip */
.sl-extra{max-width:1280px;margin:1.4rem auto;direction:rtl}
.sl-trust{display:grid;grid-template-columns:repeat(4,1fr);gap:.8rem}
.sl-trust-item{display:flex;align-items:center;gap:.8rem;background:#fff;border:1px solid var(--sl-line);border-radius:16px;padding:.9rem 1rem;box-shadow:var(--sl-sh);transition:.25s}
.sl-trust-item:hover{transform:translateY(-3px);box-shadow:var(--sl-sh-lg)}
.sl-trust-item i{width:44px;height:44px;display:grid;place-items:center;border-radius:14px;background:linear-gradient(135deg,var(--sl-primary-l),#fff);color:var(--sl-primary);font-size:1.15rem}
.sl-trust-item b{display:block;font-size:.9rem}.sl-trust-item small{color:var(--sl-muted);font-size:.74rem}
/* steps */
.sl-h{font-weight:800;font-size:1.15rem;display:flex;align-items:center;gap:.6rem;margin:2rem 0 1rem}
.sl-h::before{content:"";width:6px;height:22px;border-radius:4px;background:linear-gradient(var(--sl-accent),var(--sl-primary))}
.sl-steps-grid{display:grid;grid-template-columns:repeat(4,1fr);gap:.8rem;position:relative}
.sl-step{background:#fff;border:1px solid var(--sl-line);border-radius:18px;padding:1.1rem;text-align:center;box-shadow:var(--sl-sh)}
.sl-step span{display:grid;place-items:center;width:42px;height:42px;margin:0 auto .6rem;border-radius:50%;color:#fff;font-weight:800;background:linear-gradient(135deg,var(--sl-accent),var(--sl-accent-d));box-shadow:0 8px 16px -6px rgba(217,119,6,.7)}
.sl-step b{display:block;font-size:.9rem}.sl-step small{color:var(--sl-muted);font-size:.75rem}
/* CTA */
.sl-cta{margin-top:2rem;display:flex;align-items:center;justify-content:space-between;gap:1rem;flex-wrap:wrap;padding:1.6rem 2rem;border-radius:26px;color:#fff;
  background:radial-gradient(500px 200px at 10% 0,rgba(120,169,187,.35),transparent 70%),linear-gradient(120deg,#23495c,#356b82);box-shadow:var(--sl-sh-lg)}
.sl-cta h3{font-weight:800;margin:0 0 .3rem;font-size:1.25rem}.sl-cta p{margin:0;opacity:.9;font-size:.9rem}
.sl-cta-btns{display:flex;gap:.6rem}.sl-cta-btns a{padding:.6rem 1.3rem;border-radius:999px;background:#fff;color:#23495c;font-weight:700;text-decoration:none;transition:.2s}
.sl-cta-btns a.wa{background:#22c55e;color:#fff}.sl-cta-btns a:hover{transform:translateY(-2px)}
/* FAQ */
.sl-faq details{background:#fff;border:1px solid var(--sl-line);border-radius:14px;margin-bottom:.6rem;padding:.8rem 1rem;box-shadow:var(--sl-sh);transition:.2s}
.sl-faq summary{cursor:pointer;font-weight:700;font-size:.9rem;list-style:none;display:flex;justify-content:space-between}
.sl-faq summary::after{content:"+";color:var(--sl-primary);font-size:1.2rem;line-height:1}
.sl-faq details[open] summary::after{content:"–"}
.sl-faq details[open]{border-color:rgba(53,107,130,.4)}
.sl-faq p{margin:.6rem 0 0;color:var(--sl-muted);font-size:.85rem}
@media(max-width:767px){.sl-trust,.sl-steps-grid{grid-template-columns:repeat(2,1fr)}.sl-cta{padding:1.2rem}}

/* دسته‌بندی: کاشی‌های بزرگ‌تر */
html body.sl-v2.sl-v2 .container-category{display:flex;flex-wrap:wrap;justify-content:center;gap:.6rem;padding:1.1rem!important}
html body.sl-v2.sl-v2 .option-category{min-width:92px;background:#f6fafc;border:1px solid var(--sl-line);padding:1rem .8rem!important}
html body.sl-v2.sl-v2 .img-category{width:46px!important;height:46px!important}
/* hero: الگو و ظاهر */
html body.sl-v2.sl-v2 .hero::after{content:"";position:absolute;inset:0;pointer-events:none;background:radial-gradient(500px 240px at 90% 0,rgba(255,255,255,.18),transparent 70%)}
html body.sl-v2.sl-v2 .hero{position:relative}
/* ظاهر نرم‌تر صفحه و ورود */
@keyframes slUp{from{opacity:0;transform:translateY(14px)}to{opacity:1;transform:none}}
html body.sl-v2.sl-v2 .product-card,html body.sl-v2.sl-v2 .sl-extra>*,html body.sl-v2.sl-v2 .container-category{animation:slUp .5s both}
/* سبد خالی */
html body.sl-v2.sl-v2 .fa-shopping-basket,html body.sl-v2.sl-v2 [class*="empty"] img,html body.sl-v2.sl-v2 [class*="empty"] svg{max-width:150px;max-height:150px;opacity:.55}
html body.sl-v2.sl-v2 .product-card-price,html body.sl-v2.sl-v2 [class*="price"]{color:var(--sl-primary-d);font-weight:800}

/* ---- v2.2 فوتر یک‌ردیفه و کم‌ارتفاع + رفع اسکرول دسته‌بندی ---- */
html body.sl-v2.sl-v2 .footer-container{display:grid!important;grid-template-columns:1.1fr 1fr 1fr;align-items:center;gap:1rem 2rem!important;padding:1.1rem 1.6rem!important}
html body.sl-v2.sl-v2 .optionofsitra{display:grid!important;grid-template-columns:1fr 1fr;width:auto!important;flex:none}
html body.sl-v2.sl-v2 .option-card{width:auto!important;height:auto!important;min-height:0!important;flex-direction:row!important}
html body.sl-v2.sl-v2 .footer-container>div.border-top{width:auto!important;height:auto!important;display:flex;flex-direction:column;align-items:center;gap:.5rem}
html body.sl-v2.sl-v2 .footer-container>div.border-top h6{margin:0!important;text-align:center!important}
html body.sl-v2.sl-v2 .footer-contact{display:flex;align-items:center;gap:.6rem;width:auto!important;height:auto!important}
html body.sl-v2.sl-v2 .footer-contact-btn{padding:.35rem .8rem!important;height:auto!important;font-size:.78rem}
html body.sl-v2.sl-v2 .social-media{display:flex;gap:.6rem;width:auto!important;height:auto!important}
html body.sl-v2.sl-v2 .social{width:30px!important;height:30px!important}
html body.sl-v2.sl-v2 .social-media a{width:30px!important;height:30px!important}
html body.sl-v2.sl-v2 .wrapper-footer{display:flex!important;gap:2rem;width:auto!important;height:auto!important;justify-content:flex-end}
html body.sl-v2.sl-v2 .wrapper-footer>div{width:auto!important;height:auto!important;padding:0!important}
html body.sl-v2.sl-v2 .title-footer{margin:0 0 .3rem!important;font-weight:800;height:auto!important}
html body.sl-v2.sl-v2 .help-shop{height:auto!important;margin:0!important;padding:0!important}
html body.sl-v2.sl-v2 .option-footer{margin:.15rem 0!important;font-size:.78rem;opacity:.9}
@media(max-width:900px){html body.sl-v2.sl-v2 .footer-container{grid-template-columns:1fr}html body.sl-v2.sl-v2 .wrapper-footer{justify-content:center}}
html body.sl-v2.sl-v2 .container-category,html body.sl-v2.sl-v2 .container-category>*{height:auto!important;max-height:none!important;overflow:visible!important}
html body.sl-v2.sl-v2 .option-category{height:auto!important}
html body.sl-v2.sl-v2 .wrapper-footer{flex-direction:row!important;flex-wrap:nowrap!important;justify-content:center!important;text-align:right}
.sl-cta-btns a.wa,.sl-cta-btns a.wa *{color:#fff!important;opacity:1!important}.sl-cta-btns a:not(.wa){color:#23495c!important}
/* ---------- SitraLand unified industrial-blue design system ---------- */
html body.sl-v2 {
  --sitra-primary: #356b82;
  --sitra-primary-dark: #23495c;
  --sitra-primary-soft: #e8f1f5;
  --sitra-accent: #78a9bb;
  --sitra-ink: #20323d;
  --sitra-muted: #687984;
  --sitra-page: #f4f7f9;
  --sitra-surface: #ffffff;
  --sitra-border: #e1e9ed;
  --sitra-radius: 18px;
  --sitra-shadow: 0 10px 28px rgba(35,73,92,.07);
  background: var(--sitra-page) !important;
  color: var(--sitra-ink) !important;
}
html body.sl-v2 .sitra-app-shell { background:var(--sitra-page)!important; }
html body.sl-v2 .hero {
  background:linear-gradient(120deg,rgba(35,73,92,.97),rgba(53,107,130,.92),rgba(91,145,165,.88))!important;
  box-shadow:0 18px 42px rgba(35,73,92,.18)!important;
}
html body.sl-v2 .btn-accent,
html body.sl-v2 .btn-hero,
html body.sl-v2 .navbar-search .btn,
html body.sl-v2 .btn-primary,
html body.sl-v2 .btn-danger {
  background:linear-gradient(135deg,var(--sitra-primary),var(--sitra-primary-dark))!important;
  border-color:var(--sitra-primary)!important;
  color:#fff!important;
  box-shadow:0 6px 16px rgba(35,73,92,.16)!important;
}
html body.sl-v2 .btn-outline-primary,
html body.sl-v2 .btn-outline-danger {
  color:var(--sitra-primary)!important;
  border-color:var(--sitra-primary)!important;
  background:transparent!important;
}
html body.sl-v2 .btn-accent:hover,
html body.sl-v2 .btn-hero:hover,
html body.sl-v2 .btn-primary:hover,
html body.sl-v2 .btn-danger:hover { background:var(--sitra-primary-dark)!important; }
html body.sl-v2 .nav-basket .badge,
html body.sl-v2 .discount-number,
html body.sl-v2 .special-sale,
html body.sl-v2 .badge.bg-warning {
  background:var(--sitra-accent)!important;color:#173746!important;
}
html body.sl-v2 .title-text::before { background:linear-gradient(var(--sitra-accent),var(--sitra-primary)); }
html body.sl-v2 .category-filter-button:hover,
html body.sl-v2 .category-filter-button.active,
html body.sl-v2 .active-li,
html body.sl-v2 .active-li-home { color:var(--sitra-primary)!important;border-color:var(--sitra-primary)!important; }
html body.sl-v2 .product-card,
html body.sl-v2 .container-category,
html body.sl-v2 .container-carousel,
html body.sl-v2 .basket-box,
html body.sl-v2 .checkout-box,
html body.sl-v2 .product-box,
html body.sl-v2 .page-head-block {
  border-color:var(--sitra-border)!important;
  border-radius:var(--sitra-radius)!important;
  box-shadow:var(--sitra-shadow)!important;
}
html body.sl-v2 input:not([type=checkbox]):not([type=radio]),
html body.sl-v2 select,
html body.sl-v2 textarea,
html body.sl-v2 .form-control,
html body.sl-v2 .p-inputtext,
html body.sl-v2 .p-dropdown {
  border:1px solid #d6e1e7!important;
  border-radius:12px!important;
  background:#fff!important;
  color:var(--sitra-ink)!important;
  min-height:42px;
}
html body.sl-v2 input:focus-visible,
html body.sl-v2 select:focus-visible,
html body.sl-v2 textarea:focus-visible,
html body.sl-v2 button:focus-visible,
html body.sl-v2 a:focus-visible,
html body.sl-v2 .p-inputtext:focus-visible {
  outline:3px solid rgba(53,107,130,.28)!important;
  outline-offset:2px!important;
  border-color:var(--sitra-primary)!important;
  box-shadow:0 0 0 2px rgba(53,107,130,.08)!important;
}
html body.sl-v2 .p-datatable .p-datatable-thead>tr>th {
  background:#edf3f6!important;color:#294858!important;border-color:#dfe8ed!important;
}
html body.sl-v2 .p-datatable .p-datatable-tbody>tr>td {
  color:#425762;border-color:#e8eef1!important;
}
html body.sl-v2 a:not(.btn) { color:var(--sitra-primary)!important; }
html body.sl-v2 .text-warning,
html body.sl-v2 .text-orange { color:#9a6b27!important; }
html body.sl-v2 .text-danger { color:#b54747!important; }
html body.sl-v2 .text-success { color:#287a55!important; }

html body.sl-v2 .product-title,
html body.sl-v2 .basket-box h5,
html body.sl-v2 .page-head-block h5,
html body.sl-v2 .cards-title,
html body.sl-v2 .name-owl-carousel-o { color:var(--sitra-primary-dark)!important; }
html body.sl-v2 .product-info,
html body.sl-v2 .product-price-row,
html body.sl-v2 .product-stock-row,
html body.sl-v2 .product-quantity-label { color:var(--sitra-muted)!important; }
html body.sl-v2 .tamCoin-number,
html body.sl-v2 .view-cart-link,
html body.sl-v2 .product-box .btn-danger,
html body.sl-v2 .quantity-control button { color:var(--sitra-primary)!important; }
html body.sl-v2 .product-box .btn-danger {
  background:linear-gradient(135deg,var(--sitra-primary),var(--sitra-primary-dark))!important;
  color:#fff!important;
}
html body.sl-v2 .quantity-control,
html body.sl-v2 .add-remove-box { border-color:var(--sitra-border)!important;background:#f5f8fa!important; }
html body.sl-v2 .quantity-control button,
html body.sl-v2 .add-remove-box .btn { background:var(--sitra-primary-soft)!important;color:var(--sitra-primary-dark)!important; }
html body.sl-v2 .category-filter-button:focus-visible,
html body.sl-v2 .search-box input:focus { outline-color:var(--sitra-primary)!important; }
html body.sl-v2 .drop .cont .browse,
html body.sl-v2 .option-category:hover,
html body.sl-v2 .nav-action:hover { background:var(--sitra-primary-soft)!important;color:var(--sitra-primary-dark)!important; }
html body.sl-v2 .drop .cont .browse { background:var(--sitra-primary)!important;color:#fff!important; }
html body.sl-v2 .form-label,
html body.sl-v2 label { color:#405662; font-weight:700; }
html body.sl-v2 .form-text,
html body.sl-v2 .text-muted { color:#71818a!important; }
html body.sl-v2 .card,
html body.sl-v2 .p-card,
html body.sl-v2 .p-panel,
html body.sl-v2 .p-fieldset,
html body.sl-v2 .p-datatable,
html body.sl-v2 .p-paginator {
  border-color:var(--sitra-border)!important;
}
html body.sl-v2 .p-paginator .p-paginator-page.p-highlight {
  background:var(--sitra-primary)!important;border-color:var(--sitra-primary)!important;color:#fff!important;
}
html body.sl-v2 .p-checkbox .p-checkbox-box.p-highlight,
html body.sl-v2 .p-radiobutton .p-radiobutton-box.p-highlight {
  background:var(--sitra-primary)!important;border-color:var(--sitra-primary)!important;
}
html body.sl-v2 .navContainer,
html body.sl-v2 .admin-nav,
html body.sl-v2 .sidebar {
  border-color:var(--sitra-border)!important;
}
html body.sl-v2 .footer-container {
  background:linear-gradient(145deg,#203b4a,#294f61)!important;
  color:#f4f8fa!important;
}
html body.sl-v2 .footer-container a,
html body.sl-v2 .footer-container .title-footer { color:#f4f8fa!important; }

@media(max-width:767px) {
  html body.sl-v2 .hero { border-radius:18px!important; }
  html body.sl-v2 .appUserContainer { width:min(100% - 1.25rem,100%)!important; }
  html body.sl-v2 .product-card { border-radius:14px!important; }
}

`;

  /* SitraLand canonical design tokens and component layer */
  s.textContent += `
:root, body.sl-v2 {
  color-scheme: light;
  --sitra-primary: #356b82;
  --sitra-primary-hover: #23495c;
  --sitra-primary-dark: #23495c;
  --sitra-primary-soft: #e8f1f5;
  --sitra-accent: #78a9bb;
  --sitra-accent-strong: #4f8297;
  --sitra-accent-soft: #edf4f7;
  --sitra-ink: #20323d;
  --sitra-text: #40545f;
  --sitra-muted: #687984;
  --sitra-subtle: #87959d;
  --sitra-page: #f4f7f9;
  --sitra-surface: #ffffff;
  --sitra-surface-raised: #fbfcfd;
  --sitra-border: #e1e9ed;
  --sitra-border-strong: #cbd9df;
  --sitra-success: #287a55;
  --sitra-success-soft: #e8f5ed;
  --sitra-warning: #916019;
  --sitra-warning-soft: #fff5e5;
  --sitra-danger: #b54747;
  --sitra-danger-soft: #fceced;
  --sitra-info: #356b82;
  --sitra-info-soft: #e8f1f5;
  --sitra-radius-xs: 6px;
  --sitra-radius-sm: 10px;
  --sitra-radius-md: 14px;
  --sitra-radius-lg: 18px;
  --sitra-radius-xl: 24px;
  --sitra-shadow-sm: 0 1px 3px rgba(32,50,61,.06);
  --sitra-shadow-md: 0 8px 24px rgba(35,73,92,.08);
  --sitra-shadow-lg: 0 18px 42px rgba(35,73,92,.14);
  --sitra-space-1: .25rem;
  --sitra-space-2: .5rem;
  --sitra-space-3: .75rem;
  --sitra-space-4: 1rem;
  --sitra-space-5: 1.25rem;
  --sitra-space-6: 1.5rem;
  --sitra-space-8: 2rem;
  --sitra-control-height: 44px;
  --sitra-focus-ring: 0 0 0 3px rgba(53,107,130,.22);
  --sl-primary: var(--sitra-primary);
  --sl-primary-d: var(--sitra-primary-dark);
  --sl-primary-l: var(--sitra-primary-soft);
  --sl-accent: var(--sitra-accent);
  --sl-accent-d: var(--sitra-accent-strong);
  --sl-ink: var(--sitra-ink);
  --sl-muted: var(--sitra-muted);
  --sl-line: var(--sitra-border);
  --sl-bg: var(--sitra-page);
  --sl-card: var(--sitra-surface);
  --sl-r: var(--sitra-radius-lg);
  --sl-r-sm: var(--sitra-radius-sm);
  --sl-sh: var(--sitra-shadow-md);
  --sl-sh-lg: var(--sitra-shadow-lg);
  background: var(--sitra-page);
  color: var(--sitra-ink);
}
html body.sl-v2 {
  font-family: 'yekan-medium','myFont',Tahoma,sans-serif !important;
  font-size: 14px !important;
  line-height: 1.85 !important;
  color: var(--sitra-ink) !important;
  background: var(--sitra-page) !important;
  text-rendering: optimizeLegibility;
  -webkit-font-smoothing: antialiased;
}
html body.sl-v2 :where(h1,h2,h3,h4,h5,h6,.title-text,.admin-page-header) {
  font-family: 'yekan-bold','yekan-medium','myFont',Tahoma,sans-serif !important;
  color: var(--sitra-ink);
  line-height: 1.55;
}
html body.sl-v2 :where(p,li,td,th,label,small,.form-text) {
  line-height: 1.8;
}
html body.sl-v2 :where(.appUserContainer,.appContainer,.sitra-app-shell) {
  color: var(--sitra-ink);
}
html body.sl-v2 :where(.card,.p-card,.p-panel,.p-fieldset,.p-dialog,.p-datatable,.admin-page-header,.admin-toolbar,.basket-box,.checkout-box,.product-box,.page-head-block,.order-card,.state-panel) {
  border-color: var(--sitra-border) !important;
  border-radius: var(--sitra-radius-lg) !important;
  box-shadow: var(--sitra-shadow-md) !important;
}
html body.sl-v2 :where(.btn,.p-button) {
  min-height: var(--sitra-control-height);
  border-radius: var(--sitra-radius-sm) !important;
  font-family: 'yekan-medium','myFont',Tahoma,sans-serif !important;
  font-weight: 600;
  transition: background-color .18s ease,border-color .18s ease,color .18s ease,box-shadow .18s ease,transform .18s ease;
}
html body.sl-v2 :where(.btn-primary,.p-button:not(.p-button-outlined):not(.p-button-text)) {
  background: var(--sitra-primary) !important;
  border-color: var(--sitra-primary) !important;
  color: #fff !important;
  box-shadow: 0 4px 12px rgba(35,73,92,.14) !important;
}
html body.sl-v2 :where(.btn-primary,.p-button):hover {
  background: var(--sitra-primary-hover) !important;
  border-color: var(--sitra-primary-hover) !important;
}
html body.sl-v2 :where(.btn-outline-primary,.p-button-outlined) {
  color: var(--sitra-primary) !important;
  border-color: var(--sitra-primary) !important;
  background: transparent !important;
}
html body.sl-v2 :where(.btn-outline-primary,.p-button-outlined):hover {
  color: #fff !important;
  background: var(--sitra-primary) !important;
}
html body.sl-v2 :where(.btn-accent,.btn-hero) {
  background: var(--sitra-primary) !important;
  border-color: var(--sitra-primary) !important;
  color: #fff !important;
  box-shadow: 0 5px 14px rgba(35,73,92,.16) !important;
}
html body.sl-v2 :where(.form-control,.form-select,select,textarea,input:not([type=checkbox]):not([type=radio]),.p-inputtext,.p-select,.p-dropdown,.p-multiselect) {
  min-height: var(--sitra-control-height);
  border: 1px solid var(--sitra-border-strong) !important;
  border-radius: var(--sitra-radius-sm) !important;
  background: var(--sitra-surface) !important;
  color: var(--sitra-ink) !important;
  font-family: 'yekan-medium','myFont',Tahoma,sans-serif !important;
  box-shadow: none;
}
html body.sl-v2 :where(input,select,textarea,button,a,[tabindex]):focus-visible,
html body.sl-v2 :where(.p-inputtext,.p-dropdown,.p-select):focus-within {
  outline: 2px solid var(--sitra-primary) !important;
  outline-offset: 2px;
  box-shadow: var(--sitra-focus-ring) !important;
}
html body.sl-v2 :where(input,select,textarea):disabled,
html body.sl-v2 :where(.form-control,.form-select):disabled {
  background: #f1f4f6 !important;
  color: var(--sitra-subtle) !important;
  border-color: var(--sitra-border) !important;
  cursor: not-allowed;
}
html body.sl-v2 :where(label,.form-label,.sitra-label) {
  color: var(--sitra-text);
  font-weight: 600;
}
html body.sl-v2 :where(.text-muted,.form-text,.sitra-hint) { color: var(--sitra-muted) !important; }
html body.sl-v2 :where(.text-success,.status.shipped) { color: var(--sitra-success) !important; }
html body.sl-v2 :where(.text-warning,.status.pending) { color: var(--sitra-warning) !important; }
html body.sl-v2 :where(.text-danger,.sitra-error,.status.cancelled) { color: var(--sitra-danger) !important; }
html body.sl-v2 :where(.product-card,.sitra-card,.order-card,.state-panel,.sl-trust-item,.sl-step,.sl-faq details) {
  border: 1px solid var(--sitra-border);
  border-radius: var(--sitra-radius-lg);
  background: var(--sitra-surface);
  box-shadow: var(--sitra-shadow-sm);
}
html body.sl-v2 :where(.product-card:hover,.sitra-card:hover,.order-card:hover) {
  border-color: var(--sitra-border-strong);
  box-shadow: var(--sitra-shadow-md);
}
html body.sl-v2 .p-datatable {
  overflow: hidden;
  border: 1px solid var(--sitra-border) !important;
  border-radius: var(--sitra-radius-lg) !important;
}
html body.sl-v2 .p-datatable .p-datatable-thead > tr > th {
  background: #edf3f6 !important;
  color: var(--sitra-primary-dark) !important;
  border-color: var(--sitra-border) !important;
  font-weight: 700;
}
html body.sl-v2 .p-datatable .p-datatable-tbody > tr > td {
  background: var(--sitra-surface) !important;
  color: var(--sitra-text) !important;
  border-color: #edf1f3 !important;
}
html body.sl-v2 .p-datatable .p-datatable-tbody > tr:nth-child(even) > td {
  background: var(--sitra-surface-raised) !important;
}
html body.sl-v2 .p-datatable .p-datatable-tbody > tr:hover > td {
  background: var(--sitra-primary-soft) !important;
}
html body.sl-v2 a:not(.btn):not(.p-button) {
  color: var(--sitra-primary) !important;
  text-decoration-thickness: .06em;
  text-underline-offset: .18em;
}
html body.sl-v2 a:not(.btn):not(.p-button):hover { color: var(--sitra-primary-dark) !important; }
html body.sl-v2 :where(.badge,.status,.stock-badge) { border-radius: 999px !important; }
html body.sl-v2 .status.pending { background: var(--sitra-warning-soft) !important; }
html body.sl-v2 .status.shipped { background: var(--sitra-success-soft) !important; }
html body.sl-v2 .status.cancelled { background: var(--sitra-danger-soft) !important; }
html body.sl-v2 ::selection { background: rgba(53,107,130,.2); color: var(--sitra-ink); }
html body.sl-v2 :where(button,a,input,select,textarea) { scroll-margin-block: 6rem; }
@media (prefers-reduced-motion: reduce) {
  html body.sl-v2 *, html body.sl-v2 *::before, html body.sl-v2 *::after {
    animation-duration: .01ms !important;
    animation-iteration-count: 1 !important;
    scroll-behavior: auto !important;
    transition-duration: .01ms !important;
  }
}
@media (max-width: 767px) {
  html body.sl-v2 :where(.btn,.p-button) { min-height: 44px; }
  html body.sl-v2 :where(.appUserContainer,.appContainer) {
    padding-inline: 1rem !important;
  }
}
`;
  document.head.appendChild(s);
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

/* SitraLand v2 – extra home sections */
(function(){
  function build(){
    var home=document.querySelector('app-home .appUserContainer>div, app-home .appUserContainer');
    var hero=document.querySelector('app-home .hero');
    var car=document.querySelector('app-home app-product-carousel');
    if(!home||!hero||!car||document.getElementById('sl-trust'))return;
    var trust=document.createElement('section');trust.id='sl-trust';trust.className='sl-extra sl-trust';
    trust.innerHTML=[['fa-truck','ارسال سفارش','تهران با پست؛ شهرستان با باربری'],['fa-info-circle','شرایط گارانتی','محصولات فاقد گارانتی هستند'],['fa-headphones','پشتیبانی','شنبه تا پنجشنبه، ساعت ۹ تا ۱۸'],['fa-credit-card','روش پرداخت','فقط کارت‌به‌کارت']]
      .map(function(x){return '<div class="sl-trust-item"><i class="fa '+x[0]+'"></i><div><b>'+x[1]+'</b><small>'+x[2]+'</small></div></div>'}).join('');
    hero.insertAdjacentElement('afterend',trust);
    var after=document.createElement('div');after.id='sl-after';after.className='sl-extra';
    after.innerHTML=
     '<section class="sl-steps"><h3 class="sl-h">چطور سفارش بدهم؟</h3><div class="sl-steps-grid">'+
      [['۱','قطعه را پیدا کنید','با جستجو یا دسته‌بندی'],['۲','به سبد اضافه کنید','تعداد موردنیاز را انتخاب کنید'],['۳','اطلاعات سفارش را وارد کنید','مشخصات و نشانی تحویل را ثبت کنید'],['۴','ثبت سفارش','کد پیگیری را دریافت کنید']]
       .map(function(s){return '<div class="sl-step"><span>'+s[0]+'</span><b>'+s[1]+'</b><small>'+s[2]+'</small></div>'}).join('')+'</div></section>'+
     '<section class="sl-cta"><div><h3>دنبال قطعه خاصی هستید؟</h3><p>شماره فنی یا مدل خودرو را بفرستید؛ همکاران ما سریع پیدایش می‌کنند.</p></div>'+
      '<div class="sl-cta-btns"><a href="tel:+989126340914"><i class="fa fa-phone"></i> تماس</a></div></section>'+
     '<section class="sl-faq"><h3 class="sl-h">سوالات پرتکرار</h3>'+
      [['آیا محصولات گارانتی دارند؟','شرایط گارانتی هر کالا مطابق توضیحات همان محصول است.'],['چطور قیمت کالای بدون قیمت را بدانم؟','برای استعلام قیمت کالاهایی که با عنوان استعلام قیمت نمایش داده می‌شوند، با شماره ۰۹۱۲۶۳۴۰۹۱۴ تماس بگیرید.'],['ارسال سفارش چگونه انجام می‌شود؟','زمان و هزینه ارسال پس از بررسی سفارش با شما هماهنگ خواهد شد.'],['روش پرداخت چیست؟','پرداخت سفارش‌ها فقط به‌صورت کارت‌به‌کارت انجام می‌شود.']]
       .map(function(q){return '<details><summary>'+q[0]+'</summary><p>'+q[1]+'</p></details>'}).join('')+'</section>';
    car.insertAdjacentElement('afterend',after);
  }
  new MutationObserver(function(){ if(document.body.classList.contains('sl-v2')) build(); })
    .observe(document.documentElement,{childList:true,subtree:true});
  build();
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
