(function () {
  function initColorGrid() {
    document.querySelectorAll('.DYSHOES-pdp-color-item').forEach(function (btn) {
      btn.addEventListener('click', function () {
        var image = btn.getAttribute('data-image');
        var productId = btn.getAttribute('data-productid');
        var main = document.getElementById('main-product-img-' + productId);
        if (main && image) {
          main.setAttribute('src', image);
        }
        document.querySelectorAll('.DYSHOES-pdp-color-item').forEach(function (el) {
          el.classList.remove('is-active');
        });
        btn.classList.add('is-active');
      });
    });
  }

  function isVisible(el) {
    if (!el) return false;
    return !!(el.offsetWidth || el.offsetHeight || el.getClientRects().length);
  }

  function getAttributeBlocks() {
    return Array.prototype.slice.call(document.querySelectorAll('.attributes dt')).filter(function (dt) {
      return isVisible(dt);
    });
  }

  function findInputBlock(dt) {
    var id = dt.id || '';
    if (id.indexOf('_label_') >= 0) {
      var inputId = id.replace('_label_', '_input_');
      return document.getElementById(inputId);
    }
    return dt.nextElementSibling;
  }

  function attributeHasSelection(dd) {
    if (!dd || !isVisible(dd)) return true;

    var select = dd.querySelector('select');
    if (select) {
      var value = select.value;
      return value && value !== '0';
    }

    var checked = dd.querySelector('input[type="radio"]:checked, input[type="checkbox"]:checked');
    if (dd.querySelector('input[type="radio"], input[type="checkbox"]')) {
      return !!checked;
    }

    var text = dd.querySelector('input[type="text"], textarea');
    if (text) {
      return !!(text.value && text.value.trim());
    }

    return true;
  }

  function isRequiredAttribute(dt) {
    return !!dt.querySelector('.required');
  }

  function isSizeLikeLabel(dt) {
    var label = (dt.textContent || '').toLowerCase();
    return /numara|beden|size|ölçü|olcu/.test(label);
  }

  function ensureRealAttributesSelected() {
    var blocks = getAttributeBlocks();
    for (var i = 0; i < blocks.length; i++) {
      var dt = blocks[i];
      if (!isRequiredAttribute(dt) && !isSizeLikeLabel(dt)) continue;

      var dd = findInputBlock(dt);
      if (!attributeHasSelection(dd)) {
        showAttributeError(dt, dd);
        return false;
      }
    }
    return true;
  }

  function showAttributeError(dt, dd) {
    clearHints();
    var hint = document.createElement('p');
    hint.className = 'DYSHOES-pdp-size-hint is-visible';
    hint.textContent = 'Lütfen numara seçiniz.';
    (dd || dt).appendChild(hint);

    var target = dd || dt;
    if (target && target.scrollIntoView) {
      target.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }
    if (typeof displayBarNotification === 'function') {
      displayBarNotification('Lütfen numara seçiniz.', 'error', 3500);
    }
  }

  function clearHints() {
    document.querySelectorAll('.attributes .DYSHOES-pdp-size-hint').forEach(function (el) {
      el.remove();
    });
    document.querySelectorAll('.DYSHOES-pdp-size-hint').forEach(function (el) {
      el.hidden = true;
      el.classList.remove('is-visible');
    });
  }

  function ensureVisualSizeSelected() {
    var block = document.querySelector('.DYSHOES-pdp-size-block--visual[data-DYSHOES-size-required="true"]');
    if (!block || !isVisible(block)) return true;

    var selected = block.querySelector('.DYSHOES-pdp-size-item.is-selected, .DYSHOES-pdp-size-btn[aria-pressed="true"]');
    if (selected) return true;

    var hint = block.querySelector('.DYSHOES-pdp-size-hint');
    if (hint) {
      hint.hidden = false;
      hint.classList.add('is-visible');
    }
    block.scrollIntoView({ behavior: 'smooth', block: 'center' });
    if (typeof displayBarNotification === 'function') {
      displayBarNotification('Lütfen numara seçiniz.', 'error', 3500);
    }
    return false;
  }

  function initVisualSizePicker() {
    var block = document.querySelector('.DYSHOES-pdp-size-block--visual');
    if (!block) return;

    block.querySelectorAll('.DYSHOES-pdp-size-btn').forEach(function (btn) {
      btn.addEventListener('click', function () {
        block.querySelectorAll('.DYSHOES-pdp-size-item').forEach(function (item) {
          item.classList.remove('is-selected');
        });
        block.querySelectorAll('.DYSHOES-pdp-size-btn').forEach(function (el) {
          el.setAttribute('aria-pressed', 'false');
        });
        btn.setAttribute('aria-pressed', 'true');
        var item = btn.closest('.DYSHOES-pdp-size-item');
        if (item) item.classList.add('is-selected');
        clearHints();
      });
    });
  }

  window.DYSHOESPdp = {
    ensureSizeSelected: function () {
      clearHints();
      if (!ensureRealAttributesSelected()) return false;
      if (!ensureVisualSizeSelected()) return false;
      return true;
    }
  };

  function initGallery() {
    var gallery = document.querySelector('[data-dyshoes-gallery]');
    if (!gallery || gallery.getAttribute('data-gallery-ready') === '1') return;
    gallery.setAttribute('data-gallery-ready', '1');
    var main = gallery.querySelector('.DYSHOES-pdp-main-picture img');
    var links = gallery.querySelectorAll('.DYSHOES-pdp-zoom-link');

    function activate(button) {
      if (!button || !main) return;
      var src = button.getAttribute('data-fullsize') || button.getAttribute('data-defaultsize');
      if (src) {
        main.setAttribute('src', src);
        main.setAttribute('data-fullsize', button.getAttribute('data-fullsize') || src);
      }
      gallery.querySelectorAll('.DYSHOES-pdp-thumb').forEach(function (el) {
        el.classList.toggle('is-active', el === button);
      });
    }

    gallery.querySelectorAll('.DYSHOES-pdp-thumb').forEach(function (button) {
      button.addEventListener('click', function () { activate(button); });
    });
    var first = gallery.querySelector('.DYSHOES-pdp-thumb');
    if (first) first.classList.add('is-active');

    function pictureIdList(value) {
      return (value || '').split(',').map(function (id) { return parseInt(id, 10); }).filter(function (id) { return id > 0; });
    }

    function currentColorIds() {
      var selected = document.querySelector('.DYSHOES-pdp-color-chips input:checked');
      return selected ? pictureIdList(selected.getAttribute('data-color-pictures')) : [];
    }

    function zoomLinksForColor() {
      var ids = currentColorIds();
      var matched = [];
      links.forEach(function (link) {
        var id = parseInt(link.getAttribute('data-pictureid'), 10);
        if (!ids.length || ids.indexOf(id) >= 0) matched.push(link);
      });
      return matched.length ? matched : Array.prototype.slice.call(links);
    }

    function openZoom() {
      var items = zoomLinksForColor();
      if (!items.length) return;
      var full = main && (main.getAttribute('data-fullsize') || main.getAttribute('src'));
      var index = 0;
      items.forEach(function (link, i) {
        if (link.getAttribute('href') === full) index = i;
      });
      if (!(window.jQuery && jQuery.magnificPopup)) {
        window.open(items[index].getAttribute('href'), '_blank');
        return;
      }
      jQuery.magnificPopup.open({
        items: items.map(function (link) {
          return { src: link.getAttribute('href'), title: link.getAttribute('title') || '' };
        }),
        type: 'image',
        gallery: { enabled: items.length > 1 },
        closeOnContentClick: false
      }, index);
    }

    var zoom = gallery.querySelector('[data-dyshoes-zoom]');
    if (zoom) zoom.addEventListener('click', openZoom);

    function showPictures(ids) {
      if (!ids.length) return false;
      var first = null;
      var matched = 0;
      gallery.querySelectorAll('.DYSHOES-pdp-thumb').forEach(function (el) {
        var id = parseInt(el.getAttribute('data-pictureid'), 10);
        var show = ids.indexOf(id) >= 0;
        el.hidden = !show;
        el.style.display = show ? '' : 'none';
        if (show) {
          matched++;
          if (!first) first = el;
        }
      });
      if (!matched) {
        gallery.querySelectorAll('.DYSHOES-pdp-thumb').forEach(function (el) {
          el.hidden = false;
          el.style.display = '';
        });
        return false;
      }
      if (first) activate(first);
      return true;
    }

    function applyCheckedColor() {
      var selected = document.querySelector('.DYSHOES-pdp-color-chips input:checked');
      if (!selected) return;
      showPictures(pictureIdList(selected.getAttribute('data-color-pictures')));
    }

    document.addEventListener('change', function (event) {
      var input = event.target.closest('.DYSHOES-pdp-color-chips input');
      if (!input) return;
      if (showPictures(pictureIdList(input.getAttribute('data-color-pictures')))) return;
      var pictureId = input.getAttribute('data-pictureid');
      if (!pictureId || pictureId === '0') return;
      var thumb = gallery.querySelector('.DYSHOES-pdp-thumb[data-pictureid="' + pictureId + '"]');
      if (thumb) activate(thumb);
    });

    applyCheckedColor();
  }

  document.addEventListener('DOMContentLoaded', function () {
    initColorGrid();
    initVisualSizePicker();
    initGallery();

    document.querySelectorAll('.attributes select, .attributes input').forEach(function (el) {
      el.addEventListener('change', clearHints);
    });
  });
})();

