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
    return /numara|beden|size|Ã¶lÃ§Ã¼|olcu/.test(label);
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

  document.addEventListener('DOMContentLoaded', function () {
    initColorGrid();
    initVisualSizePicker();

    document.querySelectorAll('.attributes select, .attributes input').forEach(function (el) {
      el.addEventListener('change', clearHints);
    });
  });
})();

