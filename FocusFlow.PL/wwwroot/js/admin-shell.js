/* Shared admin shell controls for standalone admin pages (audience, etc.). */
(function () {
  "use strict";

  function t(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t(key) : key;
  }

  function currentTheme() {
    try { return localStorage.getItem("ff_admin_theme") === "dark" ? "dark" : "light"; } catch { return "light"; }
  }
  function currentLang() {
    try { return localStorage.getItem("ff_lang") === "ar" ? "ar" : "en"; } catch { return "en"; }
  }

  function sync() {
    const theme = currentTheme();
    const lang = currentLang();
    document.querySelectorAll("[data-admin-theme-seg] [data-theme]").forEach((btn) => {
      const active = btn.dataset.theme === theme;
      btn.classList.toggle("active", active);
      btn.setAttribute("aria-pressed", String(active));
    });
    document.querySelectorAll("[data-admin-lang-seg] [data-lang]").forEach((btn) => {
      const active = btn.dataset.lang === lang;
      btn.classList.toggle("active", active);
      btn.setAttribute("aria-pressed", String(active));
    });
    const themeLabel = document.getElementById("admin-theme-label");
    if (themeLabel) themeLabel.textContent = theme === "light" ? t("Admin.Common.Dark") : t("Admin.Common.Light");
  }

  function applyTheme(theme) {
    try { localStorage.setItem("ff_admin_theme", theme === "light" ? "light" : "dark"); } catch {}
    if (window.AdminThemeSync) window.AdminThemeSync.apply();
    sync();
  }

  function applyLang(lang) {
    const safe = lang === "ar" ? "ar" : "en";
    try { localStorage.setItem("ff_lang", safe); } catch {}
    // Server-rendered text comes from the ff_lang cookie, so a reload is required.
    if (window.FocusFlowI18n) window.FocusFlowI18n.applyLang(safe);
    location.reload();
  }

  document.querySelectorAll("#admin-theme-toggle, [data-admin-theme-toggle]").forEach((btn) => {
    btn.addEventListener("click", () => applyTheme(currentTheme() === "light" ? "dark" : "light"));
  });
  document.querySelectorAll("#admin-lang-toggle, [data-admin-lang-toggle]").forEach((btn) => {
    btn.addEventListener("click", () => applyLang(currentLang() === "ar" ? "en" : "ar"));
  });
  document.querySelectorAll("[data-admin-theme-seg] [data-theme]").forEach((btn) => {
    btn.addEventListener("click", () => applyTheme(btn.dataset.theme));
  });
  document.querySelectorAll("[data-admin-lang-seg] [data-lang]").forEach((btn) => {
    btn.addEventListener("click", () => applyLang(btn.dataset.lang));
  });

  const menu = document.getElementById("admin-menu-btn");
  const sidebar = document.getElementById("admin-sidebar");
  const close = document.getElementById("admin-sidebar-close");
  const backdrop = document.getElementById("admin-backdrop");
  if (menu && sidebar) menu.addEventListener("click", () => sidebar.classList.add("open"));
  if (close && sidebar) close.addEventListener("click", () => sidebar.classList.remove("open"));
  if (backdrop && sidebar) backdrop.addEventListener("click", () => sidebar.classList.remove("open"));

  window.addEventListener("ff:langchange", sync);
  sync();
})();
