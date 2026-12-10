(() => {
  const btn = document.querySelector("[data-DYSHOES-scroll-top]");
  if (!btn) return;

  const showThreshold = 320;
  let ticking = false;

  const prefersReducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

  const setVisible = (visible) => {
    btn.hidden = !visible;
    btn.classList.toggle("is-visible", visible);
  };

  const onScroll = () => {
    if (ticking) return;
    ticking = true;
    window.requestAnimationFrame(() => {
      setVisible(window.scrollY > showThreshold);
      ticking = false;
    });
  };

  const scrollToTop = () => {
    if (prefersReducedMotion) {
      window.scrollTo(0, 0);
      return;
    }
    window.scrollTo({ top: 0, behavior: "smooth" });
  };

  window.addEventListener("scroll", onScroll, { passive: true });
  onScroll();

  btn.addEventListener("click", scrollToTop);
})();

