(function () {
  // Align the heart with the visible photo when object-fit: contain adds space.
  function alignWishlistHeart(card) {
    var visual = card.querySelector('.DYSHOES-frame-visual');
    var media = card.querySelector('.DYSHOES-frame-media');
    var img = card.querySelector('.DYSHOES-frame-img');
    if (!visual || !media || !img || !img.naturalWidth || !img.naturalHeight) return;
    var width = media.clientWidth;
    var height = media.clientHeight;
    var scale = Math.min(width / img.naturalWidth, height / img.naturalHeight);
    visual.style.setProperty('--photo-inset-x', Math.max(0, (width - img.naturalWidth * scale) / 2) + 'px');
    visual.style.setProperty('--photo-inset-top', Math.max(0, height - img.naturalHeight * scale) + 'px');
  }

  var photoObserver = typeof ResizeObserver !== 'undefined'
    ? new ResizeObserver(function (entries) {
        entries.forEach(function (entry) {
          alignWishlistHeart(entry.target.closest('.DYSHOES-frame-card'));
        });
      })
    : null;

  var observedCards = new WeakSet();
  function initPhotoAlignment() {
    document.querySelectorAll('.DYSHOES-frame-card').forEach(function (card) {
      if (observedCards.has(card)) return;
      var img = card.querySelector('.DYSHOES-frame-img');
      var visual = card.querySelector('.DYSHOES-frame-visual');
      if (!img || !visual) return;
      observedCards.add(card);
      img.addEventListener('load', function () { alignWishlistHeart(card); });
      if (photoObserver) photoObserver.observe(visual);
      alignWishlistHeart(card);
    });
  }

  initPhotoAlignment();
  function bindCatalogAlignment() {
    if (window.jQuery && window.CatalogProducts) {
      window.jQuery(window.CatalogProducts).on('loaded', initPhotoAlignment);
    }
  }
  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', bindCatalogAlignment);
  } else {
    bindCatalogAlignment();
  }

  function imageList(value) {
    return (value || '').split('|').map(function (url) { return url.trim(); }).filter(Boolean);
  }

  var warmed = Object.create(null);
  function preload(urls) {
    urls.forEach(function (url) {
      if (!url || warmed[url]) return;
      warmed[url] = true;
      var img = new Image();
      img.decoding = 'async';
      img.src = url;
    });
  }

  function activeImages(card) {
    var dot = card.querySelector('.DYSHOES-color-dot.is-active');
    if (dot) return imageList(dot.getAttribute('data-images'));
    var media = card.querySelector('.DYSHOES-frame-media');
    return imageList(media && media.getAttribute('data-images'));
  }

  function show(card, src) {
    var img = card.querySelector('.DYSHOES-frame-img');
    if (!img || !src || img.getAttribute('src') === src) return;
    var token = (card._frameToken || 0) + 1;
    card._frameToken = token;
    var loader = new Image();
    var apply = function () {
      if (card._frameToken !== token) return;
      img.setAttribute('src', src);
    };
    loader.onload = apply;
    loader.src = src;
    if (loader.complete && loader.naturalWidth) apply();
  }

  function applyColor(card, dot) {
    card.querySelectorAll('.DYSHOES-color-dot').forEach(function (el) {
      var on = el === dot;
      el.classList.toggle('is-active', on);
      el.setAttribute('aria-pressed', on ? 'true' : 'false');
    });
    var images = imageList(dot.getAttribute('data-images'));
    var href = dot.getAttribute('data-href');
    var media = card.querySelector('.DYSHOES-frame-media');
    if (media) {
      if (images.length) media.setAttribute('data-images', images.join('|'));
      if (href) media.setAttribute('href', href);
    }
    var title = card.querySelector('.DYSHOES-frame-title a');
    if (title && href) title.setAttribute('href', href);
    preload(images);
    card._frameIndex = 0;
    if (images.length) show(card, images[0]);
    if (card.matches(':hover')) startCycle(card);
  }

  function stop(card) {
    if (!card._frameTimer) return;
    window.clearInterval(card._frameTimer);
    card._frameTimer = null;
  }

  function startCycle(card) {
    stop(card);
    if (activeImages(card).length < 2) return;
    card._frameIndex = 0;
    card._frameTimer = window.setInterval(function () {
      var current = activeImages(card);
      if (current.length < 2) return;
      card._frameIndex = ((card._frameIndex || 0) + 1) % current.length;
      show(card, current[card._frameIndex]);
    }, 650);
  }

  document.addEventListener('mouseover', function (event) {
    var card = event.target.closest('.DYSHOES-frame-card');
    if (!card || card.contains(event.relatedTarget)) return;
    card.querySelectorAll('.DYSHOES-color-dot').forEach(function (dot) {
      var list = imageList(dot.getAttribute('data-images'));
      if (list.length) preload(list.slice(0, 1));
    });
    preload(activeImages(card));
    startCycle(card);
  });

  document.addEventListener('mouseout', function (event) {
    var card = event.target.closest('.DYSHOES-frame-card');
    if (!card || card.contains(event.relatedTarget)) return;
    stop(card);
    var images = activeImages(card);
    card._frameIndex = 0;
    if (images.length) show(card, images[0]);
  });

  document.addEventListener('pointerover', function (event) {
    var dot = event.target.closest('.DYSHOES-frame-card .DYSHOES-color-dot');
    if (!dot) return;
    preload(imageList(dot.getAttribute('data-images')));
  });

  document.addEventListener('click', function (event) {
    var dot = event.target.closest('.DYSHOES-frame-card .DYSHOES-color-dot');
    if (!dot) return;
    event.preventDefault();
    event.stopPropagation();
    var card = dot.closest('.DYSHOES-frame-card');
    if (!card || dot.classList.contains('is-active')) return;
    applyColor(card, dot);
  });
})();
