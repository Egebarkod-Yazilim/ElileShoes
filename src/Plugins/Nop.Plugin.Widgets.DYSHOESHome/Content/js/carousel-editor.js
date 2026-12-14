(function ($) {
    'use strict';
    $(function () {
        $('.carousel-picker').each(function () {
            var picker = this;
            var $picker = $(picker);
            var list = picker.querySelector('.carousel-selected-products');
            var $search = $picker.find('.carousel-product-search');
            var results = picker.querySelector('.carousel-picker-results');
            var $status = $picker.find('.carousel-picker-status');
            var source = document.getElementById('ProductSections_' + picker.dataset.sectionIndex + '__ProductSource');
            var timer, pending, revision = 0, dragged = null;

            function sync() {
                var rows = Array.from(list.children);
                $picker.find('.carousel-product-ids').val(rows.map(function (row) { return row.dataset.productId; }).join(','));
                rows.forEach(function (row, index) {
                    row.querySelector('[data-move="up"]').disabled = index === 0;
                    row.querySelector('[data-move="down"]').disabled = index === rows.length - 1;
                });
            }

            function clearResults() {
                results.replaceChildren();
                results.hidden = true;
            }

            function moveButton(direction, label) {
                return $('<button>', { type: 'button', class: 'btn btn-default btn-sm', text: direction === 'up' ? '↑' : '↓', 'aria-label': label })
                    .attr('data-move', direction);
            }

            function addProduct(product) {
                if (Array.from(list.children).some(function (row) { return row.dataset.productId === String(product.id); })) {
                    $status.text('Bu ürün zaten bölümde bulunuyor.');
                    return;
                }
                if (list.children.length >= 100) {
                    $status.text('Bir bölüme en fazla 100 ürün ekleyebilirsiniz.');
                    return;
                }
                var $row = $('<li>', { class: 'carousel-selected-product', draggable: true }).attr('data-product-id', product.id);
                $('<span>', { class: 'carousel-drag-handle', text: '⠿', 'aria-hidden': 'true' }).appendTo($row);
                var $name = $('<span>', { class: 'carousel-product-name', text: product.name + (product.published ? '' : ' (Yayında değil)') + ' ' }).appendTo($row);
                $('<small>', { class: 'text-muted', text: (product.sku || '') + ' (#' + product.id + ')' }).appendTo($name);
                var $actions = $('<div>', { class: 'carousel-product-actions' }).appendTo($row);
                moveButton('up', 'Ürünü yukarı taşı').appendTo($actions);
                moveButton('down', 'Ürünü aşağı taşı').appendTo($actions);
                $('<button>', { type: 'button', class: 'btn btn-default btn-sm', text: 'Kaldır' }).attr('data-remove-product', '').appendTo($actions);
                $row.appendTo(list);
                if (source) $(source).val('Selected').trigger('change');
                sync();
                clearResults();
                $search.val('').trigger('focus');
                $status.text('Ürün eklendi. Değişiklikleri kaydetmeyi unutmayın.');
            }

            $search.on('input', function () {
                clearTimeout(timer);
                var requestRevision = ++revision;
                if (pending) pending.abort();
                clearResults();
                var term = this.value.trim();
                if (term.length < 3) { $status.text(''); return; }
                $status.text('Aranıyor…');
                timer = setTimeout(function () {
                    var data = { term: term };
                    addAntiForgeryToken(data);
                    pending = $.ajax({ url: picker.dataset.searchUrl, type: 'POST', data: data, dataType: 'json' })
                        .done(function (products) {
                            if (requestRevision !== revision) return;
                            clearResults();
                            if (!Array.isArray(products)) { $status.text('Ürün araması tamamlanamadı. Sayfayı yenileyip tekrar deneyin.'); return; }
                            $status.text(products.length ? 'Eklemek istediğiniz ürünü seçin.' : 'Ürün bulunamadı. Başka bir ad veya kod deneyin.');
                            products.forEach(function (product) {
                                var $item = $('<li>');
                                $('<button>', { type: 'button', text: product.name + ' — ' + (product.sku || '') + ' (#' + product.id + ')' + (product.published ? '' : ' (Yayında değil)') })
                                    .on('click', function () { addProduct(product); }).appendTo($item);
                                $item.appendTo(results);
                            });
                            results.hidden = products.length === 0;
                        }).fail(function (_, status) {
                            if (status !== 'abort' && requestRevision === revision) $status.text('Arama yapılamadı. Bağlantınızı kontrol edip tekrar deneyin.');
                        });
                }, 350);
            }).on('keydown', function (event) {
                if (event.key === 'Enter') event.preventDefault();
                if (event.key === 'Escape') {
                    ++revision;
                    clearTimeout(timer);
                    if (pending) pending.abort();
                    clearResults();
                    $status.text('');
                }
            });

            $(list).on('click', '[data-remove-product], [data-move]', function () {
                var row = this.closest('[data-product-id]');
                if (this.hasAttribute('data-remove-product')) {
                    row.remove();
                    $status.text('Ürün bölümden kaldırıldı.');
                } else if (this.dataset.move === 'up' && row.previousElementSibling) {
                    list.insertBefore(row, row.previousElementSibling);
                } else if (this.dataset.move === 'down' && row.nextElementSibling) {
                    list.insertBefore(row.nextElementSibling, row);
                }
                sync();
            });

            list.addEventListener('dragstart', function (event) {
                dragged = event.target.closest('[data-product-id]');
                if (!dragged) return;
                event.dataTransfer.effectAllowed = 'move';
                event.dataTransfer.setData('text/plain', dragged.dataset.productId);
                dragged.classList.add('is-dragging');
            });
            list.addEventListener('dragover', function (event) {
                if (!dragged) return;
                event.preventDefault();
                event.dataTransfer.dropEffect = 'move';
                var target = event.target.closest('[data-product-id]');
                if (target && target !== dragged) {
                    var bounds = target.getBoundingClientRect();
                    list.insertBefore(dragged, event.clientY < bounds.top + bounds.height / 2 ? target : target.nextSibling);
                }
            });
            list.addEventListener('drop', function (event) {
                if (dragged) { event.preventDefault(); sync(); $status.text('Ürün sırası güncellendi.'); }
            });
            list.addEventListener('dragend', function () {
                if (dragged) dragged.classList.remove('is-dragging');
                dragged = null;
                sync();
            });
            sync();
        });
    });
})(jQuery);
