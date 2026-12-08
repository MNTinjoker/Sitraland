// Fetch public site branding before Angular's application bundles execute.
// The promise is reused by SiteBrandingService to avoid a duplicate API request.
(function () {
  try {
    var request = fetch('/api/siteSettings/getSettings', { credentials: 'same-origin' })
      .then(function (response) {
        if (!response.ok) throw new Error('Branding request failed');
        return response.json();
      });
    window.__sitraEarlyBrandingPromise = request;

    request.then(function (result) {
      var raw = result && result.data && result.data.heroBanner;
      if (!raw) return;

      var imageUrl = String(raw).trim();
      var isExternal = imageUrl.indexOf('http://') === 0 || imageUrl.indexOf('https://') === 0;
      if (!isExternal) {
        imageUrl = imageUrl.split(String.fromCharCode(92)).join('/');
        while (imageUrl.charAt(0) === '/') imageUrl = imageUrl.slice(1);
        if (imageUrl.toLowerCase().indexOf('images/') === 0) imageUrl = imageUrl.slice(7);
      } else {
        try {
          var parsed = new URL(imageUrl, location.origin);
          if (parsed.origin === location.origin && parsed.pathname.indexOf('/images/') === 0) {
            imageUrl = parsed.pathname.slice('/images/'.length);
            isExternal = false;
          }
        } catch (_) {}
      }

      var preloadUrl = imageUrl;
      var imageSrcSet = '';
      var parts = imageUrl.split('/');
      if (!isExternal && parts.length === 2 && parts[0] === 'Site' &&
          /^[a-zA-Z0-9._-]+[.](jpg|jpeg|png|webp)$/i.test(parts[1])) {
        var fileName = encodeURIComponent(parts[1]);
        preloadUrl = '/api/imageVariants/Site/' + fileName + '?width=960';
        imageSrcSet = [480, 800, 1200, 1600].map(function (width) {
          return '/api/imageVariants/Site/' + fileName + '?width=' + width + ' ' + width + 'w';
        }).join(', ');
      } else if (!isExternal) {
        preloadUrl = '/images/' + imageUrl.split('/').map(encodeURIComponent).join('/');
      }

      var link = document.querySelector('link[data-sitra-hero-preload]');
      if (!link) {
        link = document.createElement('link');
        link.rel = 'preload';
        link.as = 'image';
        link.setAttribute('fetchpriority', 'high');
        link.setAttribute('data-sitra-hero-preload', 'true');
        document.head.appendChild(link);
      }
      link.href = preloadUrl;
      if (imageSrcSet) {
        link.setAttribute('imagesrcset', imageSrcSet);
        link.setAttribute('imagesizes', '100vw');
      }
    }).catch(function () {});
  } catch (_) {}
})();
