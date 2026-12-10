(function () {
  function applySkinClass() {
    if (!document.body) return;
    document.body.classList.add('admin-modern-skin');
  }

  function polishDataTables() {
    document.querySelectorAll('.dataTables_wrapper').forEach(function (wrap) {
      wrap.classList.add('ams-datatable');
    });
  }

  function polishCards() {
    document.querySelectorAll('.card-header .card-title').forEach(function (title) {
      if (!title.textContent.trim()) return;
      title.classList.add('ams-card-title');
    });
  }

  function boot() {
    applySkinClass();
    polishDataTables();
    polishCards();

    if (window.jQuery) {
      jQuery(document).on('draw.dt', function () {
        polishDataTables();
      });
    }
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', boot);
  } else {
    boot();
  }
})();
