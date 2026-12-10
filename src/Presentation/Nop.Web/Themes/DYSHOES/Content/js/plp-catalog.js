(function () {
  function initCatalogCards(root) {
    var scope = root || document;
    scope.querySelectorAll('.DYSHOES-product-card--catalog').forEach(function (card) {
      if (card.dataset.plpInit === '1') {
        return;
      }

      card.dataset.plpInit = '1';

      var swatches = card.querySelectorAll('.DYSHOES-variant-swatch');
      var primary = card.querySelector('.DYSHOES-product-img--primary');
      var hover = card.querySelector('.DYSHOES-product-img--hover');
      var primarySrc = primary ? primary.getAttribute('src') : '';
      var hoverSrc = hover ? hover.getAttribute('src') : '';

      swatches.forEach(function (swatch, index) {
        swatch.addEventListener('mouseenter', function () {
          if (!primary || !hover) {
            return;
          }

          if (index === 0) {
            primary.setAttribute('src', primarySrc);
            hover.setAttribute('src', hoverSrc);
            return;
          }

          var temp = primary.getAttribute('src');
          primary.setAttribute('src', hover.getAttribute('src'));
          hover.setAttribute('src', temp || hoverSrc);
        });
      });
    });
  }

  document.addEventListener('DOMContentLoaded', function () {
    initCatalogCards(document);
  });

  if (window.jQuery && window.CatalogProducts) {
    jQuery(CatalogProducts).on('loaded', function () {
      initCatalogCards(document);
    });
  }
})();

