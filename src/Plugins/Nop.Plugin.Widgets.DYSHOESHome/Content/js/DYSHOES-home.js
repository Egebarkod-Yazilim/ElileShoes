(function () {
  function isDesktop() {
    return window.matchMedia('(min-width: 768px)').matches;
  }

  function ensureVideoSource(video) {
    if (!video) return;
    var source = video.querySelector('source[data-src]');
    if (!source) return;
    if (!source.getAttribute('src')) {
      source.setAttribute('src', source.getAttribute('data-src'));
      video.load();
    }
  }

  function syncHeroVideos(swiper) {
    if (!swiper || !swiper.slides) return;
    var desktop = isDesktop();
    swiper.slides.forEach(function (slide) {
      var video = slide.querySelector('video.DYSHOES-hero-slide-video');
      if (!video) return;
      if (!desktop) {
        video.pause();
        return;
      }
      var active = slide.classList.contains('swiper-slide-active');
      if (active) {
        ensureVideoSource(video);
        var playPromise = video.play();
        if (playPromise && typeof playPromise.catch === 'function') {
          playPromise.catch(function () { /* autoplay may be blocked */ });
        }
      } else {
        video.pause();
        try { video.currentTime = 0; } catch (e) { /* ignore */ }
      }
    });
  }

  function initCarousel(wrap) {
    var swiperEl = wrap.querySelector('.DYSHOES-product-swiper');
    if (!swiperEl) return;

    var prevBtn = wrap.querySelector('.DYSHOES-carousel-nav--prev');
    var nextBtn = wrap.querySelector('.DYSHOES-carousel-nav--next');
    var slidesPerView = parseInt(wrap.dataset.slidesPerView || '5', 10);
    if (!slidesPerView || slidesPerView < 1) slidesPerView = 5;

    if (typeof Swiper !== 'undefined') {
      new Swiper(swiperEl, {
        slidesPerView: 2.2,
        spaceBetween: 12,
        navigation: {
          prevEl: prevBtn,
          nextEl: nextBtn
        },
        breakpoints: {
          640: { slidesPerView: Math.min(3, slidesPerView), spaceBetween: 14 },
          900: { slidesPerView: Math.min(4, slidesPerView), spaceBetween: 16 },
          1200: { slidesPerView: slidesPerView, spaceBetween: 16 }
        }
      });
      return;
    }

    swiperEl.style.display = 'flex';
    swiperEl.style.overflowX = 'auto';
    swiperEl.style.scrollSnapType = 'x mandatory';
    swiperEl.style.gap = '16px';

    if (prevBtn) {
      prevBtn.addEventListener('click', function () {
        swiperEl.scrollBy({ left: -240, behavior: 'smooth' });
      });
    }
    if (nextBtn) {
      nextBtn.addEventListener('click', function () {
        swiperEl.scrollBy({ left: 240, behavior: 'smooth' });
      });
    }
  }

  function initHeroSlider(section) {
    var swiperEl = section.querySelector('.DYSHOES-hero-swiper');
    if (!swiperEl || typeof Swiper === 'undefined') return;

    var autoplay = section.dataset.heroAutoplay === 'true';
    var delay = parseInt(section.dataset.heroDelay || '5000', 10);
    var loop = section.dataset.heroLoop === 'true';
    var pagination = section.dataset.heroPagination === 'true';
    var slideCount = swiperEl.querySelectorAll('.swiper-slide').length;

    var swiper = new Swiper(swiperEl, {
      slidesPerView: 1,
      spaceBetween: 0,
      loop: loop && slideCount > 1,
      speed: 700,
      autoplay: autoplay && slideCount > 1 ? { delay: delay, disableOnInteraction: false } : false,
      pagination: pagination && slideCount > 1 ? {
        el: section.querySelector('.DYSHOES-hero-pagination'),
        clickable: true
      } : false,
      on: {
        init: function () { syncHeroVideos(this); },
        slideChange: function () { syncHeroVideos(this); }
      }
    });

    syncHeroVideos(swiper);
    window.addEventListener('resize', function () { syncHeroVideos(swiper); }, { passive: true });
  }

  function boot() {
    document.querySelectorAll('.DYSHOES-hero-slider').forEach(initHeroSlider);
    var carousels = document.querySelectorAll('.DYSHOES-product-carousel-wrap');
    if (!('IntersectionObserver' in window)) {
      carousels.forEach(initCarousel);
      return;
    }
    // Initialize below-the-fold carousels shortly before they enter the viewport.
    var observer = new IntersectionObserver(function (entries) {
      entries.forEach(function (entry) {
        if (!entry.isIntersecting) return;
        observer.unobserve(entry.target);
        initCarousel(entry.target);
      });
    }, { rootMargin: '300px 0px' });
    carousels.forEach(function (carousel) { observer.observe(carousel); });
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', boot);
  } else {
    boot();
  }
})();
