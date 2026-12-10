(() => {
  if (typeof Swiper === "undefined") return;

  const initCarousel = (root) => {
    const swiperEl = root.querySelector(".DYSHOES-picked-swiper");
    const progressBar = root.querySelector(".DYSHOES-picked-progress-bar");
    const prevBtn = root.querySelector(".DYSHOES-picked-nav--prev");
    const nextBtn = root.querySelector(".DYSHOES-picked-nav--next");
    if (!swiperEl) return;

    const slideCount = swiperEl.querySelectorAll(".swiper-slide").length;
    const prefersReducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const canAutoplay = slideCount > 2 && !prefersReducedMotion;

    new Swiper(swiperEl, {
      slidesPerView: 2,
      slidesPerGroup: 1,
      spaceBetween: 0,
      speed: 900,
      loop: slideCount > 3,
      loopAdditionalSlides: 3,
      grabCursor: true,
      watchSlidesProgress: true,
      autoplay: canAutoplay
        ? {
            delay: 4000,
            disableOnInteraction: false,
            pauseOnMouseEnter: true,
          }
        : false,
      navigation: {
        prevEl: prevBtn,
        nextEl: nextBtn,
      },
      breakpoints: {
        560: {
          slidesPerView: 2,
        },
        980: {
          slidesPerView: 3,
        },
        1280: {
          slidesPerView: 5,
        },
      },
      on: {
        autoplayTimeLeft(_swiper, _time, progress) {
          if (progressBar) {
            progressBar.style.width = `${(1 - progress) * 100}%`;
          }
        },
        slideChange() {
          if (progressBar && canAutoplay) {
            progressBar.style.width = "0%";
          }
        },
      },
    });

    if (!canAutoplay && progressBar) {
      progressBar.closest(".DYSHOES-picked-progress")?.classList.add("is-hidden");
    }
  };

  document.querySelectorAll("[data-DYSHOES-product-carousel]").forEach(initCarousel);
})();

