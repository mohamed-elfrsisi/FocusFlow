/* FocusFlow i18n: key-based strings served from /api/i18n/{culture}.
 *
 * Server markup renders text with @L["Key"]; client-rendered markup uses
 * I18n.t("Key") or a data-i18n="Key" attribute. The key -> text map is loaded
 * once per page from the endpoint and cached for the session.
 *
 * Every surface reads its text from the shared resx key set; there is no
 * English-sentence fallback dictionary any more.
 */
(function () {
  "use strict";

  // The legacy English-sentence dictionary has been retired: every surface now
  // reads its text from the shared resx key set through I18n.t("Key").
  var observer = null;
  var translating = false;
  var timer = null;

  function detectLang() {
    var htmlLang = (document.documentElement.getAttribute("lang") || "").toLowerCase();
    if (htmlLang.indexOf("ar") === 0) return "ar";
    if (htmlLang.indexOf("en") === 0) return "en";
    var cookie = readCookie("ff_lang");
    if (cookie === "ar" || cookie === "en") return cookie;
    try { return localStorage.getItem("ff_lang") === "ar" ? "ar" : "en"; } catch (e) { return "en"; }
  }

  var LANG = detectLang();
  var MAP = {};
  (function () {
    var payload = window.__I18N__;
    if (payload && typeof payload === "object") {
      MAP = payload.strings && typeof payload.strings === "object" ? payload.strings : payload;
    }
  })();

  function readCookie(name) {
    var match = document.cookie.match(new RegExp("(?:^|; )" + name + "=([^;]*)"));
    return match ? decodeURIComponent(match[1]) : null;
  }

  function setLangCookie(lang) {
    document.cookie = "ff_lang=" + lang + "; path=/; max-age=31536000; SameSite=Lax";
  }

  /* ---------------------------------------------------------------- lookups */
  /** t("Nav.Home") -> string. Extra arguments fill {0}, {1}, ... placeholders. */
  function t(key, a, b, c, d) {
    if (!key) return "";
    var value = MAP[key];
    if (value === undefined || value === null) value = key;
    var args = arguments;
    if (args.length > 1 && value.indexOf("{") !== -1) {
      value = value.replace(/\{(\d)\}/g, function (match, index) {
        var arg = args[Number(index) + 1];
        return arg === undefined || arg === null ? match : String(arg);
      });
    }
    return value;
  }

  /** Fill a string that already came from the server with runtime values. */
  function format(template, a, b, c) {
    var args = arguments;
    return String(template === undefined || template === null ? "" : template).replace(/\{(\d)\}/g, function (match, index) {
      var arg = args[Number(index) + 1];
      return arg === undefined || arg === null ? match : String(arg);
    });
  }

  /* ------------------------------------------------------ data-i18n markup */
  var TEXT_ATTR = "data-i18n";
  var ATTR_MAP = [
    ["data-i18n-placeholder", "placeholder"],
    ["data-i18n-title", "title"],
    ["data-i18n-aria-label", "aria-label"],
    ["data-i18n-alt", "alt"],
    ["data-i18n-value", "value"]
  ];
  var SELECTOR = "[" + TEXT_ATTR + "]," + ATTR_MAP.map(function (pair) { return "[" + pair[0] + "]"; }).join(",");

  function applyNode(el) {
    if (!el || el.nodeType !== 1) return;
    if (el.hasAttribute(TEXT_ATTR)) {
      var textKey = el.getAttribute(TEXT_ATTR);
      if (textKey) el.textContent = t(textKey);
    }
    for (var i = 0; i < ATTR_MAP.length; i++) {
      var key = el.getAttribute(ATTR_MAP[i][0]);
      if (key) el.setAttribute(ATTR_MAP[i][1], t(key));
    }
  }

  function applyMarkup(root) {
    var scope = root && root.nodeType === 1 ? root : document.body;
    if (!scope) return;
    if (scope.matches && scope.matches(SELECTOR)) applyNode(scope);
    if (scope.querySelectorAll) {
      var nodes = scope.querySelectorAll(SELECTOR);
      for (var i = 0; i < nodes.length; i++) applyNode(nodes[i]);
    }
  }

  /* ------------------------------------- legacy English-text pass (temporary) */
  /* -------------------------------------------------------------- observer */
  var pendingNodes = new Set();
  function flushPending() {
    timer = null;
    if (translating || pendingNodes.size === 0) {
      pendingNodes.clear();
      return;
    }
    var list = Array.from(pendingNodes);
    pendingNodes.clear();
    list.forEach(function (el) {
      if (!document.body.contains(el)) return;
      applyMarkup(el);
    });
  }

  function queue(node) {
    if (!node) return;
    if (node.nodeType === 1) pendingNodes.add(node);
    else if (node.nodeType === 3 && node.parentElement) pendingNodes.add(node.parentElement);
    if (pendingNodes.size && !timer) timer = setTimeout(flushPending, 24);
  }

  function ensureObserver() {
    if (observer || !document.body || typeof MutationObserver === "undefined") return;
    observer = new MutationObserver(function (mutations) {
      if (translating) return;
      for (var i = 0; i < mutations.length; i++) {
        var mutation = mutations[i];
        if (mutation.type === "attributes") {
          queue(mutation.target);
          continue;
        }
        var added = mutation.addedNodes;
        for (var j = 0; j < added.length; j++) queue(added[j]);
      }
    });
    observer.observe(document.body, {
      childList: true,
      subtree: true,
      attributes: true,
      attributeFilter: ["data-i18n", "data-i18n-placeholder", "data-i18n-title", "data-i18n-aria-label", "data-i18n-alt", "data-i18n-value"]
    });
  }

  /* ------------------------------------------------------------------ apply */
  function applyLang(lang) {
    var safe = lang === "ar" ? "ar" : "en";
    LANG = safe;
    try { localStorage.setItem("ff_lang", safe); } catch (e) {}
    setLangCookie(safe);
    document.documentElement.lang = safe;
    document.documentElement.dir = safe === "ar" ? "rtl" : "ltr";
    applyMarkup(document.body);
    try { window.dispatchEvent(new CustomEvent("ff:langchange", { detail: { lang: safe } })); } catch (e) {}
    ensureObserver();
    var toggles = document.querySelectorAll("[data-ff-lang-toggle]");
    toggles.forEach(function (btn) {
      var label = btn.querySelector("[data-lang-label]");
      if (label) label.textContent = safe === "ar" ? "EN" : "AR";
      btn.setAttribute("title", safe === "ar" ? "Switch to English" : "التبديل إلى العربية");
    });
  }

  function toggleLang() {
    var next = LANG === "ar" ? "en" : "ar";
    setLangCookie(next);
    try { localStorage.setItem("ff_lang", next); } catch (e) {}
    location.reload();
  }

  window.FocusFlowI18n = {
    lang: LANG,
    getLang: function () { return LANG; },
    t: t,
    format: format,
    apply: applyMarkup,
    applyLang: applyLang,
    toggleLang: toggleLang,
    keys: function () { return Object.keys(MAP); }
  };

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", function () { applyLang(LANG); });
  } else {
    applyLang(LANG);
  }
})();
