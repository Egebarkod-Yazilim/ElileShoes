(() => {
  document.querySelectorAll('[data-account-dropdown]').forEach((account) => {
    const button = account.querySelector('[data-account-toggle]');
    const menu = account.querySelector('.DYSHOES-account-panel');
    if (!button || !menu) return;

    const setOpen = (open) => {
      button.setAttribute('aria-expanded', String(open));
      menu.hidden = !open;
    };

    button.addEventListener('click', () => setOpen(menu.hidden));
    document.addEventListener('click', (event) => {
      if (!account.contains(event.target)) setOpen(false);
    });
    document.addEventListener('focusin', (event) => {
      if (!account.contains(event.target)) setOpen(false);
    });
    account.addEventListener('keydown', (event) => {
      if (event.key === 'Escape' && !menu.hidden) {
        event.preventDefault();
        setOpen(false);
        button.focus();
      }
    });
  });

  const header = document.querySelector("[data-DYSHOES-header]");
  const drawer = document.querySelector("[data-DYSHOES-drawer]");
  if (!header || !drawer) return;

  const toggle = header.querySelector("[data-DYSHOES-nav-toggle]");
  const panel = drawer.querySelector(".DYSHOES-nav-drawer-panel");
  const closeTriggers = drawer.querySelectorAll("[data-DYSHOES-drawer-close]");
  const searchWrap = header.querySelector("[data-DYSHOES-search]");
  const searchToggle = header.querySelector("[data-DYSHOES-search-toggle]");

  const setDrawerOpen = (open) => {
    document.body.classList.toggle("DYSHOES-drawer-open", open);
    document.body.classList.toggle("DYSHOES-nav-lock", open);
    header.classList.toggle("is-nav-open", open);
    drawer.setAttribute("aria-hidden", open ? "false" : "true");
    // Prevent focusable children inside aria-hidden drawer (a11y).
    if ("inert" in drawer) {
      drawer.inert = !open;
    }
    if (toggle) toggle.setAttribute("aria-expanded", open ? "true" : "false");
    if (open && panel) {
      const closeBtn = panel.querySelector(".DYSHOES-drawer-close");
      if (closeBtn) closeBtn.focus();
    }
  };

  // Closed by default.
  if ("inert" in drawer) drawer.inert = true;

  const onScroll = () => {
    header.classList.toggle("is-scrolled", window.scrollY > 12);
  };

  window.addEventListener("scroll", onScroll, { passive: true });
  onScroll();

  const syncHeroHeight = () => {
    document.documentElement.style.setProperty("--DYSHOES-header-offset", `${header.offsetHeight}px`);
  };
  syncHeroHeight();
  window.addEventListener("resize", syncHeroHeight, { passive: true });

  if (toggle) {
    toggle.addEventListener("click", () => {
      if (searchWrap) {
        searchWrap.classList.remove("is-open");
        header.classList.remove("is-search-open");
        if (searchToggle) searchToggle.setAttribute("aria-expanded", "false");
      }
      setDrawerOpen(!document.body.classList.contains("DYSHOES-drawer-open"));
    });
  }

  closeTriggers.forEach((el) => {
    el.addEventListener("click", () => setDrawerOpen(false));
  });

  document.addEventListener("keydown", (event) => {
    if (event.key === "Escape") {
      setDrawerOpen(false);
      if (searchWrap) {
        searchWrap.classList.remove("is-open");
        header.classList.remove("is-search-open");
        if (searchToggle) searchToggle.setAttribute("aria-expanded", "false");
      }
    }
  });

  // Category links and the logo are also navigation links, not only .menu__link.
  drawer.addEventListener("click", (event) => {
    if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    const link = event.target.closest("a[href]");
    if (!link || !drawer.contains(link)) return;
    const href = link.getAttribute("href").trim();
    if (!href || href === "#" || /^javascript:/i.test(href)) return;
    setDrawerOpen(false);
  });

  // A page restored from browser history must not retain its navigation overlay.
  window.addEventListener("pageshow", () => {
    setDrawerOpen(false);
  });

  if (searchWrap && searchToggle) {
    searchToggle.addEventListener("click", () => {
      const open = searchWrap.classList.toggle("is-open");
      header.classList.toggle("is-search-open", open);
      searchToggle.setAttribute("aria-expanded", open ? "true" : "false");
      if (open) {
        setDrawerOpen(false);
        const input = searchWrap.querySelector("input.search-box-text");
        if (input) window.setTimeout(() => input.focus(), 80);
      }
    });

    document.addEventListener("click", (event) => {
      if (!searchWrap.contains(event.target)) {
        searchWrap.classList.remove("is-open");
        header.classList.remove("is-search-open");
        searchToggle.setAttribute("aria-expanded", "false");
      }
    });
  }
})();

