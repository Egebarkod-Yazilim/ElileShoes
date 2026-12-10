/* DYSHOES checkout â€” stacked steps after address */
var DYSHOESCheckout = {
  init: function () {
    var self = this;

    $(document).on('accordion_section_opened', function (e) {
      if (e.previousSectionId === 'opc-billing') {
        self.completeBillingStep();
      }
      if (e.previousSectionId === 'opc-shipping') {
        self.completeBillingStep();
      }
      if (e.previousSectionId === 'opc-shipping_method') {
        self.completeShippingMethodStep();
      }
      self.refreshStackedSteps();
    });

    $(document).on('change', '#co-shipping-method-form input[name="shippingoption"]', function () {
      if ($('#opc-shipping_method').hasClass('active') && Checkout.loadWaiting === false) {
        ShippingMethod.save();
      }
    });

    $(document).on('change', '#payment-method-block input[name="paymentmethod"]', function () {
      self.syncPaymentPanels();
      self.refreshTermsWarning();
    });

    $(document).on('change', '#DYSHOES-payment-terms', function () {
      self.refreshTermsWarning();
    });

    $(document).ajaxComplete(function (_event, _xhr, settings) {
      if (settings.url && settings.url.indexOf('OpcSaveShippingMethod') >= 0) {
        self.completeShippingMethodStep();
        self.refreshOrderTotals();
      }
      if (settings.url && settings.url.indexOf('OpcSavePaymentMethod') >= 0) {
        self.refreshOrderTotals();
      }
    });
  },

  refreshStackedSteps: function () {
    $('.DYSHOES-step-complete .step.a-item').show();
  },

  getBillingSummaryHtml: function () {
    var $select = $('#billing-address-select');
    if ($select.length && $select.val() && $select.val() !== '0') {
      return '<p>' + $('<div/>').text($select.find('option:selected').text()).html() + '</p>';
    }

    var first = $('#BillingNewAddress_FirstName').val() || '';
    var last = $('#BillingNewAddress_LastName').val() || '';
    var phone = $('#BillingNewAddress_PhoneNumber').val() || '';
    var address = $('#BillingNewAddress_Address1').val() || '';
    var city = $('#BillingNewAddress_City').val() || '';
    var state = $('#BillingNewAddress_StateProvinceId option:selected').text() || '';
    var zip = $('#BillingNewAddress_ZipPostalCode').val() || '';
    var title = $('#BillingNewAddress_Address2').val() || '';

    var lines = [];
    if (title) lines.push('<strong>' + $('<div/>').text(title).html() + '</strong>');
    if (first || last) lines.push('<p>' + $('<div/>').text((first + ' ' + last).trim()).html() + '</p>');
    if (address) lines.push('<p>' + $('<div/>').text(address).html() + '</p>');
    if (city || state || zip) {
      lines.push('<p>' + $('<div/>').text([city, state, zip].filter(Boolean).join(' / ')).html() + '</p>');
    }
    if (phone) lines.push('<p>' + $('<div/>').text(phone).html() + '</p>');
    return lines.join('');
  },

  completeBillingStep: function () {
    $('#billing-summary-body').html(this.getBillingSummaryHtml());
    $('#opc-billing').addClass('DYSHOES-step-complete');
    $('#billing-step-panel').hide();
    $('#billing-step-summary').show();
    this.refreshStackedSteps();
  },

  completeShippingMethodStep: function () {
    var $selected = $('#co-shipping-method-form input[name="shippingoption"]:checked');
    if (!$selected.length) return;

    var label = $('label[for="' + $selected.attr('id') + '"]').text() || $selected.val().split('___')[0];
    $('#shipping-method-summary-body').text(label.trim());
    $('#opc-shipping_method').addClass('DYSHOES-step-complete');
    $('#shipping-method-step-panel').hide();
    $('#shipping-method-step-summary').show();
    this.refreshStackedSteps();
  },

  editBillingStep: function () {
    $('#opc-billing').removeClass('DYSHOES-step-complete');
    $('#billing-step-summary').hide();
    $('#billing-step-panel').show();
    Accordion.openSection('#opc-billing');
  },

  editShippingMethodStep: function () {
    $('#opc-shipping_method').removeClass('DYSHOES-step-complete');
    $('#shipping-method-step-summary').hide();
    $('#shipping-method-step-panel').show();
    Accordion.openSection('#opc-shipping_method');
  },

  syncPaymentPanels: function () {
    $('.DYSHOES-payment-option').removeClass('DYSHOES-payment-option--active');
    $('.DYSHOES-payment-option input[name="paymentmethod"]:checked').closest('.DYSHOES-payment-option').addClass('DYSHOES-payment-option--active');
  },

  refreshTermsWarning: function () {
    var $card = $('.DYSHOES-payment-option--active.DYSHOES-payment-option--card');
    var $warning = $('#DYSHOES-payment-terms-warning');
    if (!$card.length) {
      $warning.hide();
      return;
    }
    var accepted = $('#DYSHOES-payment-terms').is(':checked');
    $warning.toggle(!accepted);
  },

  validatePaymentTerms: function () {
    var $card = $('.DYSHOES-payment-option--active.DYSHOES-payment-option--card');
    if ($card.length && !$('#DYSHOES-payment-terms').is(':checked')) {
      $('#DYSHOES-payment-terms-warning').show();
      $('html, body').animate({ scrollTop: $('#DYSHOES-payment-terms-warning').offset().top - 120 }, 200);
      return false;
    }
    return true;
  },

  refreshOrderTotals: function () {
    $.get(window.location.href, function (html) {
      var $parsed = $($.parseHTML(html));
      var $newAside = $parsed.find('.DYSHOES-checkout-aside').html();
      if ($newAside) {
        $('.DYSHOES-checkout-aside').html($newAside);
      }
    });
  }
};

$(function () {
  DYSHOESCheckout.init();

  var billingNext = Billing.nextStep;
  Billing.nextStep = function (response) {
    var result = billingNext.apply(Billing, arguments);
    if (response && !response.error) {
      DYSHOESCheckout.completeBillingStep();
    }
    return result;
  };

  var shippingMethodNext = ShippingMethod.nextStep;
  ShippingMethod.nextStep = function (response) {
    var result = shippingMethodNext.apply(ShippingMethod, arguments);
    if (response && !response.error) {
      DYSHOESCheckout.completeShippingMethodStep();
      DYSHOESCheckout.refreshOrderTotals();
    }
    return result;
  };

  var paymentSave = PaymentMethod.save;
  PaymentMethod.save = function () {
    if (!DYSHOESCheckout.validatePaymentTerms()) {
      return false;
    }
    return paymentSave.apply(PaymentMethod, arguments);
  };
});

