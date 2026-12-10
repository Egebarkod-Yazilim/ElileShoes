(function () {
  var root = document.getElementById("dys-spin");
  var launcher = document.getElementById("dys-spin-launcher");
  if (!root)
    return;

  var dismissKey = "dys-spin-dismiss";
  var rotor = root.querySelector(".dys-spin__rotor");
  var wheel = root.querySelector(".dys-spin__wheel-wrap");
  var form = root.querySelector(".dys-spin__form");
  var error = root.querySelector(".dys-spin__error");
  var submit = root.querySelector(".dys-spin__submit");
  var resultText = root.querySelector(".dys-spin__result p");
  var phone = root.querySelector("[name='phone']");
  var sliceCount = parseInt(root.getAttribute("data-slices"), 10) || 10;
  var spinning = false;

  if (launcher) {
    launcher.addEventListener("click", open);
  }

  if (!(window.sessionStorage && sessionStorage.getItem(dismissKey) === "1")) {
    window.setTimeout(open, 700);
  }

  root.querySelector(".dys-spin__close").addEventListener("click", close);
  root.addEventListener("click", function (event) {
    if (event.target === root)
      close();
  });

  wheel.addEventListener("click", function () {
    spin();
  });
  wheel.addEventListener("keydown", function (event) {
    if (event.key === "Enter" || event.key === " ") {
      event.preventDefault();
      spin();
    }
  });

  phone.addEventListener("input", function () {
    var digits = phone.value.replace(/\D/g, "");
    if (digits.indexOf("90") === 0)
      digits = digits.slice(2);
    if (digits.indexOf("0") === 0)
      digits = digits.slice(1);
    digits = digits.slice(0, 10);
    var parts = [digits.slice(0, 3), digits.slice(3, 6), digits.slice(6, 8), digits.slice(8, 10)].filter(Boolean);
    phone.value = parts.join(" ");
  });

  form.addEventListener("submit", function (event) {
    event.preventDefault();
    spin();
  });

  function open() {
    if (root.classList.contains("is-won"))
      return;
    root.classList.add("is-open");
    if (launcher)
      launcher.classList.add("is-hidden");
  }

  function close() {
    root.classList.remove("is-open");
    if (!root.classList.contains("is-won")) {
      if (window.sessionStorage)
        sessionStorage.setItem(dismissKey, "1");
      if (launcher)
        launcher.classList.remove("is-hidden");
    }
  }

  function spin() {
    if (spinning || root.classList.contains("is-won"))
      return;
    if (!validate())
      return;

    error.textContent = "";
    spinning = true;
    submit.disabled = true;
    wheel.setAttribute("aria-disabled", "true");

    var tokenInput = form.querySelector("input[name='__RequestVerificationToken']");
    fetch(root.getAttribute("data-url"), {
      method: "POST",
      headers: {
        "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
        "RequestVerificationToken": tokenInput ? tokenInput.value : "",
        "X-Requested-With": "XMLHttpRequest"
      },
      body: new URLSearchParams(new FormData(form))
    }).then(function (response) {
      return response.text().then(function (text) {
        try {
          return JSON.parse(text);
        } catch (e) {
          return null;
        }
      });
    }).then(function (data) {
      if (!data || !data.success) {
        stopRotor();
        error.textContent = (data && data.message) || "Çark çevrilemedi. Tekrar deneyin.";
        spinning = false;
        submit.disabled = false;
        wheel.removeAttribute("aria-disabled");
        return;
      }

      var wait = landOn(typeof data.sliceIndex === "number" ? data.sliceIndex : 0);
      window.setTimeout(function () {
        resultText.textContent = data.message;
        root.classList.add("is-won");
        if (launcher)
          launcher.classList.add("is-won");
        if (window.sessionStorage)
          sessionStorage.removeItem(dismissKey);
        if (/\/cart\/|\/checkout/i.test(window.location.pathname))
          window.setTimeout(function () { window.location.reload(); }, 900);
      }, wait);
    }).catch(function () {
      stopRotor();
      error.textContent = "Bağlantı kurulamadı. Tekrar deneyin.";
      spinning = false;
      submit.disabled = false;
      wheel.removeAttribute("aria-disabled");
    });
  }

  function validate() {
    var name = (form.fullName.value || "").trim();
    var digits = (form.phone.value || "").replace(/\D/g, "");
    if (digits.indexOf("90") === 0)
      digits = digits.slice(2);
    if (digits.indexOf("0") === 0)
      digits = digits.slice(1);

    if (name.split(/\s+/).length < 2) {
      error.textContent = "Çevirmek için ad ve soyad girin.";
      form.fullName.focus();
      return false;
    }
    if (digits.length !== 10 || digits.charAt(0) !== "5") {
      error.textContent = "Çevirmek için geçerli bir cep telefonu girin.";
      form.phone.focus();
      return false;
    }
    if (!form.kvkkAccepted.checked) {
      error.textContent = "Çevirmek için KVKK metnini onaylayın.";
      form.kvkkAccepted.focus();
      return false;
    }
    return true;
  }

  function readAngle() {
    var transform = window.getComputedStyle(rotor).transform;
    if (!transform || transform === "none")
      return -18;
    var match = transform.match(/matrix\(([^)]+)\)/);
    if (!match)
      return -18;
    var parts = match[1].split(",");
    return Math.atan2(parseFloat(parts[1]), parseFloat(parts[0])) * (180 / Math.PI);
  }

  function lock(angle) {
    rotor.style.transition = "none";
    rotor.style.transform = "rotate(" + angle + "deg)";
    void rotor.offsetWidth;
  }

  function landOn(sliceIndex) {
    var current = readAngle();
    var sliceAngle = 360 / sliceCount;
    var desired = -((sliceIndex + 0.5) * sliceAngle);
    var currentMod = ((current % 360) + 360) % 360;
    var desiredMod = ((desired % 360) + 360) % 360;
    var extra = (desiredMod - currentMod + 360) % 360;
    if (extra < 40)
      extra += 360;
    var next = current + 720 + extra;
    lock(current);
    rotor.classList.add("is-spinning");
    rotor.style.transition = "transform 3.4s cubic-bezier(0.12, 0.62, 0.08, 1)";
    rotor.style.transform = "rotate(" + next + "deg)";
    return 3500;
  }

  function stopRotor() {
    lock(readAngle());
    rotor.style.transition = "";
    rotor.classList.remove("is-spinning");
  }
})();
