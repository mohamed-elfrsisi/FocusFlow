/* Focus Flow phone behaviour: viewport, history screens, sheets and gestures. */
(function () {
  "use strict";

  const mq = window.matchMedia("(max-width: 900px)");
  const isRtl = () => document.documentElement.dir === "rtl";
  const root = document.documentElement;

  /* ---------- Viewport height and keyboard ---------- */
  function syncViewport() {
    const vv = window.visualViewport;
    const height = vv ? vv.height : window.innerHeight;
    root.style.setProperty("--app-h", height + "px");
    const keyboard = vv ? Math.max(0, window.innerHeight - vv.height - vv.offsetTop) : 0;
    root.style.setProperty("--kb", keyboard + "px");
    document.body.classList.toggle("kb-open", keyboard > 120);
    if (keyboard > 0) window.scrollTo(0, 0);
  }
  if (window.visualViewport) {
    visualViewport.addEventListener("resize", syncViewport);
    visualViewport.addEventListener("scroll", syncViewport);
  }
  window.addEventListener("orientationchange", () => setTimeout(syncViewport, 250));
  syncViewport();

  /* ---------- Screen stack ---------- */
  const Screens = {
    push(name, extra) {
      const state = Object.assign({}, history.state || {}, { screen: name }, extra || {});
      history.pushState(state, "", location.href);
      document.body.dataset.screen = name;
      document.body.dataset.level = "detail";
      document.dispatchEvent(new CustomEvent("m:screen", { detail: { name } }));
    },
    back() {
      if (history.state && history.state.screen) history.back();
      else this.reset();
    },
    reset() {
      document.body.dataset.screen = "list";
      document.body.dataset.level = document.body.dataset.rootLevel || "root";
      document.dispatchEvent(new CustomEvent("m:screen", { detail: { name: "list" } }));
    }
  };
  document.body.dataset.rootLevel = document.body.dataset.level || "root";

  /* ---------- Bottom sheet ---------- */
  let sheetEl = null;

  function closeSheet(fromPop) {
    if (!sheetEl) return;
    const sheet = sheetEl;
    sheetEl = null;
    sheet.scrim.classList.remove("show");
    sheet.panel.classList.remove("show");
    setTimeout(() => {
      sheet.scrim.remove();
      sheet.panel.remove();
      if (typeof sheet.onClose === "function") sheet.onClose();
    }, 220);
    document.body.classList.remove("m-sheet-open");
    if (!fromPop && history.state && history.state.sheet) history.back();
  }

  function openSheet({ title, content, actions, full, onClose }) {
    closeSheet();
    const scrim = document.createElement("div");
    scrim.className = "m-sheet-scrim";
    const panel = document.createElement("div");
    panel.className = "m-sheet" + (full ? " full" : "");
    panel.setAttribute("role", "dialog");
    panel.setAttribute("aria-modal", "true");
    panel.innerHTML = '<div class="m-sheet-grab"></div>' +
      (title ? '<div class="m-sheet-title"></div>' : "") +
      '<div class="m-sheet-body"></div>';
    if (title) panel.querySelector(".m-sheet-title").textContent = title;
    const body = panel.querySelector(".m-sheet-body");
    if (content) body.appendChild(content);
    (actions || []).forEach((action) => {
      const button = document.createElement("button");
      button.type = "button";
      button.className = "m-sheet-action" + (action.danger ? " danger" : "");
      button.textContent = action.label;
      button.addEventListener("click", () => {
        closeSheet();
        if (action.run) action.run();
      });
      body.appendChild(button);
    });
    document.body.append(scrim, panel);
    const parentState = Object.assign({}, history.state || {}, {
      screen: (history.state && history.state.screen) || document.body.dataset.screen || "list",
      sheet: true
    });
    history.pushState(parentState, "", location.href);
    requestAnimationFrame(() => {
      scrim.classList.add("show");
      panel.classList.add("show");
    });
    scrim.addEventListener("click", () => closeSheet());
    document.body.classList.add("m-sheet-open");

    let startY = null;
    let distance = 0;
    const grab = panel.querySelector(".m-sheet-grab");
    grab.addEventListener("pointerdown", (event) => {
      startY = event.clientY;
      grab.setPointerCapture(event.pointerId);
      panel.style.transition = "none";
    });
    grab.addEventListener("pointermove", (event) => {
      if (startY == null) return;
      distance = Math.max(0, event.clientY - startY);
      panel.style.transform = "translateY(" + distance + "px)";
    });
    grab.addEventListener("pointerup", () => {
      panel.style.transition = "";
      panel.style.transform = "";
      if (distance > 90) closeSheet();
      startY = null;
      distance = 0;
    });
    sheetEl = { scrim, panel, onClose };
    return { close: closeSheet, body };
  }

  /* ---------- Long press ---------- */
  function onLongPress(el, handler, ms) {
    let timer = null;
    let x = 0;
    let y = 0;
    el.addEventListener("pointerdown", (event) => {
      x = event.clientX;
      y = event.clientY;
      timer = setTimeout(() => {
        if (navigator.vibrate) navigator.vibrate(10);
        handler(event);
        timer = null;
      }, ms || 450);
    });
    ["pointerup", "pointercancel", "pointerleave"].forEach((name) => {
      el.addEventListener(name, () => { clearTimeout(timer); timer = null; });
    });
    el.addEventListener("pointermove", (event) => {
      if (timer && Math.hypot(event.clientX - x, event.clientY - y) > 8) {
        clearTimeout(timer);
        timer = null;
      }
    });
    el.addEventListener("contextmenu", (event) => {
      if (mq.matches) event.preventDefault();
    });
  }

  /* ---------- Swipe ---------- */
  function onSwipe(el, options) {
    const settings = options || {};
    if (!el) return; // a missing element must never stop a page from loading
    const min = settings.min || 60;
    let x0 = 0;
    let y0 = 0;
    let active = false;
    el.addEventListener("touchstart", (event) => {
      const touch = event.touches[0];
      x0 = touch.clientX;
      y0 = touch.clientY;
      const edge = settings.edge || 0;
      active = !edge || (isRtl() ? window.innerWidth - x0 : x0) <= edge;
    }, { passive: true });
    el.addEventListener("touchend", (event) => {
      if (!active) return;
      const touch = event.changedTouches[0];
      const dx = touch.clientX - x0;
      const dy = touch.clientY - y0;
      if (Math.abs(dx) < min || Math.abs(dx) < Math.abs(dy) * 1.5) return;
      const direction = isRtl() ? -dx : dx;
      if (direction > 0) settings.right && settings.right();
      else settings.left && settings.left();
    }, { passive: true });
  }

  /* ---------- Activity ---------- */
  function openActivity() {
    if (document.body.classList.contains("m-activity-open")) return;
    document.body.classList.add("m-activity-open");
    Screens.push("activity");
    if (typeof window.toggleNotifications === "function") window.toggleNotifications(true);
  }

  function closeActivity() {
    if (history.state && history.state.screen === "activity") {
      history.back();
      return;
    }
    document.body.classList.remove("m-activity-open");
    if (typeof window.toggleNotifications === "function") window.toggleNotifications(false);
    Screens.reset();
  }

  function applyScreen(name) {
    document.body.dataset.screen = name;
    document.body.dataset.level = name === "list" ? (document.body.dataset.rootLevel || "root") : "detail";
    if (name !== "activity") {
      document.body.classList.remove("m-activity-open");
      if (typeof window.toggleNotifications === "function") window.toggleNotifications(false);
    }
    document.dispatchEvent(new CustomEvent("m:screen", { detail: { name } }));
  }

  window.addEventListener("popstate", (event) => {
    if (sheetEl) closeSheet(true);
    applyScreen((event.state && event.state.screen) || "list");
  });

  document.addEventListener("keydown", (event) => {
    if (event.key !== "Escape") return;
    if (sheetEl) closeSheet();
    else if (document.body.classList.contains("m-activity-open")) closeActivity();
  });

  mq.addEventListener("change", (event) => {
    const body = document.body;
    if (!event.matches || body.dataset.shell !== "workspace" || body.dataset.screen) return;
    const url = new URL(location.href);
    body.dataset.screen = /^#(channel=|dm=|home)/.test(url.hash) || url.searchParams.has("dm") ? "chat" : url.searchParams.has("teamId") ? "channels" : "list";
    body.dataset.level = body.dataset.screen === "list" ? (body.dataset.rootLevel || "root") : "detail";
  });

  window.MobileNav = {
    Screens,
    openSheet,
    closeSheet,
    onLongPress,
    onSwipe,
    openActivity,
    closeActivity,
    isMobile: () => mq.matches
  };
})();
