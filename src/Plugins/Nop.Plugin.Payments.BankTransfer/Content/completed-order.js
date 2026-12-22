(function () {
  if (window.snBankCompletedCopyBound) return;
  window.snBankCompletedCopyBound = true;
  document.addEventListener('click', async function (event) {
    var button = event.target.closest('[data-bank-iban]');
    if (!button) return;
    var region = button.closest('.sn-bank-completed');
    var live = region && region.querySelector('[role="status"]');
    var value = (button.getAttribute('data-bank-iban') || '').replace(/\s/g, '');
    try {
      if (navigator.clipboard && window.isSecureContext) {
        await navigator.clipboard.writeText(value);
      } else {
        var helper = document.createElement('textarea');
        helper.value = value;
        helper.style.position = 'fixed';
        helper.style.opacity = '0';
        helper.setAttribute('readonly', '');
        document.body.appendChild(helper);
        try {
          helper.select();
          if (!document.execCommand('copy')) throw new Error('Copy failed');
        } finally { helper.remove(); }
        button.focus();
      }
      button.setAttribute('data-copied', 'true');
      if (live) live.textContent = button.getAttribute('data-success');
      window.setTimeout(function () { button.removeAttribute('data-copied'); }, 1800);
    } catch (error) {
      if (live) live.textContent = button.getAttribute('data-error');
    }
  });
})();
