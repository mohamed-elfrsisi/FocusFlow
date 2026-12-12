/* Progressive enhancement for the Razor login/register pages. The forms work without JavaScript. */
(function () {
  "use strict";

  // Focus the first field only with a mouse, so phones don't open the keyboard on page load.
  const first = document.querySelector("[data-autofocus]");
  if (first && window.matchMedia("(pointer: fine)").matches) first.focus({ preventScroll: true });

  function passwordScore(value) {
    let score = 0;
    if (value.length >= 8) score++;
    if (/\p{Lu}/u.test(value) && /\p{Ll}/u.test(value)) score++;
    if (/\d/.test(value)) score++;
    if (/[^\p{L}\d]/u.test(value)) score++;
    return score;
  }

  document.querySelectorAll("[data-toggle-password]").forEach((button) => {
    const input = button.closest(".input-wrap").querySelector("input");
    button.addEventListener("click", () => {
      const show = input.type === "password";
      input.type = show ? "text" : "password";
      button.textContent = show ? "Hide" : "Show";
      button.setAttribute("aria-pressed", String(show));
      button.setAttribute("aria-label", show ? "Hide password" : "Show password");
    });
  });

  const passwordInput = document.querySelector("[data-password-input]");
  const meter = document.querySelector("[data-password-meter]");
  const label = document.querySelector("[data-password-label]");
  if (passwordInput && meter) {
    const fill = meter.querySelector("span");
    const words = ["Too short", "Weak", "Fair", "Good", "Strong"];
    const colors = ["var(--c-danger)", "var(--c-danger)", "var(--c-medium)", "var(--c-success)", "var(--c-success)"];
    passwordInput.addEventListener("input", () => {
      const value = passwordInput.value;
      const score = value ? passwordScore(value) : 0;
      fill.style.width = (value ? Math.max(1, score) * 25 : 0) + "%";
      fill.style.background = colors[score];
      if (label && value) label.textContent = words[score];
    });
  }

  document.querySelectorAll("form[data-loading-text]").forEach((form) => {
    form.addEventListener("submit", (event) => {
      const submitter = event.submitter;
      if (submitter && submitter.hasAttribute("formnovalidate")) return;
      const button = submitter || form.querySelector("button[type=submit]");
      if (!button) return;
      button.dataset.label = button.textContent;
      button.textContent = form.dataset.loadingText;
      // Disable after the browser has collected the form data.
      setTimeout(() => { button.disabled = true; }, 0);
    });
  });

  // Restore buttons when the page is shown from the back/forward cache.
  window.addEventListener("pageshow", (event) => {
    if (!event.persisted) return;
    document.querySelectorAll("button[data-label]").forEach((button) => {
      button.textContent = button.dataset.label;
      button.disabled = false;
    });
  });
})();
