(function () {
  function imageList(value) {
    return (value || '').split('|').map(function (url) { return url.trim(); }).filter(Boolean);
  }

  function activeImages(card) {
    var swatch = card.querySelector('.DYSHOES-frame-swatch.is-active');
    if (swatch) return imageList(swatch.getAttribute('data-images'));
    var media = card.querySelector('.DYSHOES-frame-media');
    return imageList(media && media.getAttribute('data-images'));
  }

  function show(card, src) {
    var img = card.querySelector('.DYSHOES-frame-img');
    if (!img || !src || img.getAttribute('src') === src) return;
    img.setAttribute('src', src);
  }

  document.addEventListener('mouseover', function (event) {
    var card = event.target.closest('.DYSHOES-frame-card');
    if (!card || card.contains(event.relatedTarget)) return;
    var images = activeImages(card);
    if (images.length < 2) return;
    var index = 0;
    card._frameTimer = window.setInterval(function () {
      var current = activeImages(card);
      if (current.length < 2) return;
      index = (index + 1) % current.length;
      show(card, current[index]);
    }, 700);
  });

  document.addEventListener('mouseout', function (event) {
    var card = event.target.closest('.DYSHOES-frame-card');
    if (!card || card.contains(event.relatedTarget)) return;
    if (card._frameTimer) {
      window.clearInterval(card._frameTimer);
      card._frameTimer = null;
    }
    var images = activeImages(card);
    if (images.length) show(card, images[0]);
  });

  document.addEventListener('click', function (event) {
    var button = event.target.closest('.DYSHOES-frame-swatch');
    if (!button) return;
    event.preventDefault();
    event.stopPropagation();
    var card = button.closest('.DYSHOES-frame-card');
    if (!card) return;
    card.querySelectorAll('.DYSHOES-frame-swatch').forEach(function (el) {
      el.classList.toggle('is-active', el === button);
    });
    var images = imageList(button.getAttribute('data-images'));
    if (images.length) show(card, images[0]);
  });
})();
