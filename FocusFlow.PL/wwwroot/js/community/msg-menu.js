/* One message-actions menu shared by channel chat, the community DM pane and the /friends DM view.
   Desktop: the tools appear on hover (and on keyboard focus) and the ⋯ button opens the menu.
   Touch: a long press on the message opens the same menu; the tools stay visible at low opacity. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }
  const C = window.Community;
  if (!C) return;

  const LONG_PRESS_MS = 480;
  const MOVE_TOLERANCE = 10;

  let current = null; // the menu that is on screen right now

  function close() {
    if (!current) return;
    const menu = current;
    current = null;
    document.removeEventListener("pointerdown", menu.onPointerDown, true);
    document.removeEventListener("keydown", menu.onKey, true);
    window.removeEventListener("resize", menu.onViewport);
    window.removeEventListener("scroll", menu.onViewport, true);
    menu.panel.remove();
    if (menu.trigger) menu.trigger.setAttribute("aria-expanded", "false");
    if (menu.onClose) menu.onClose();
  }

  function pointRect(x, y) {
    return { top: y, bottom: y, left: x, right: x };
  }

  /** Keeps the panel inside the viewport, right-aligned to the trigger. */
  function place(panel, box) {
    panel.style.visibility = "hidden";
    panel.style.left = "0px";
    panel.style.top = "0px";
    const size = panel.getBoundingClientRect();
    const width = size.width || 220;
    const height = size.height || 200;
    const anchorRight = typeof box.right === "number" ? box.right : box.left;
    let left = anchorRight - width;
    left = Math.max(8, Math.min(window.innerWidth - width - 8, left));
    let top = box.bottom + 6;
    if (top + height > window.innerHeight - 8) top = Math.max(8, box.top - height - 6);
    panel.style.left = Math.round(left) + "px";
    panel.style.top = Math.round(top) + "px";
    panel.style.visibility = "visible";
  }

  function buildPanel(items, ctx) {
    const panel = UI.el("div", { class: "cm-menu", role: "menu", "aria-label": T("Chat.MessageActions") });
    items.forEach((item) => {
      if (!item || item.hidden) return;
      if (item.separator) {
        panel.appendChild(UI.el("div", { class: "cm-menu-sep", role: "separator" }));
        return;
      }
      const button = UI.el("button", {
        type: "button",
        role: "menuitem",
        class: "cm-menu-item" + (item.danger ? " danger" : ""),
        tabindex: "-1"
      }, [
        UI.el("span", { class: "cm-menu-ico", "aria-hidden": "true", text: item.icon || "" }),
        UI.el("span", { class: "cm-menu-label", text: item.label })
      ]);
      button.addEventListener("click", () => {
        close();
        try { item.onSelect(ctx); } catch (error) { C.fail(error); }
      });
      panel.appendChild(button);
    });
    return panel;
  }

  /**
   * Opens the actions menu.
   * @param {Element} trigger the ⋯ button that owns the menu (may be hidden on touch)
   * @param {Array} items [{ icon, label, danger, separator, hidden, onSelect(ctx) }]
   * @param {Object} [options] { box: DOMRect-like anchor, onClose }
   */
  function open(trigger, items, options) {
    close();
    const opts = options || {};
    const ctx = { trigger: trigger || null, row: opts.row || null, close };
    const list = (typeof items === "function" ? items(ctx) : items) || [];
    if (!list.length) return null;
    const panel = buildPanel(list, ctx);
    document.body.appendChild(panel);
    const box = opts.box || (trigger ? trigger.getBoundingClientRect() : pointRect(8, 8));
    place(panel, box);

    const menu = {
      panel,
      trigger: trigger || null,
      onClose: opts.onClose,
      onPointerDown: (event) => {
        if (panel.contains(event.target)) return;
        if (trigger && trigger.contains(event.target)) return;
        close();
      },
      onViewport: () => close(),
      onKey: (event) => {
        const buttons = [...panel.querySelectorAll(".cm-menu-item")];
        const index = buttons.indexOf(document.activeElement);
        if (event.key === "Escape") { event.preventDefault(); close(); if (trigger) trigger.focus(); return; }
        if (event.key === "Tab") { close(); return; }
        if (event.key === "ArrowDown" || event.key === "ArrowUp") {
          event.preventDefault();
          if (!buttons.length) return;
          const step = event.key === "ArrowDown" ? 1 : -1;
          const next = index < 0 ? (step > 0 ? 0 : buttons.length - 1) : (index + step + buttons.length) % buttons.length;
          buttons[next].focus();
        }
      }
    };
    current = menu;
    if (trigger) trigger.setAttribute("aria-expanded", "true");
    document.addEventListener("pointerdown", menu.onPointerDown, true);
    document.addEventListener("keydown", menu.onKey, true);
    window.addEventListener("resize", menu.onViewport);
    window.addEventListener("scroll", menu.onViewport, true);
    const first = panel.querySelector(".cm-menu-item");
    if (first) first.focus({ preventScroll: true });
    return menu;
  }

  /**
   * Wires a message row: hover/keyboard trigger on desktop, long press on touch.
   * @param {Object} options
   *   row     the message element that gets the hover/long-press handlers
   *   host    element the tools bar is appended to (defaults to row)
   *   items   function(ctx) returning the menu items
   *   onReact optional quick-reaction handler: function(anchor)
   */
  function attach(options) {
    const row = options.row;
    const host = options.host || row;
    if (!row || !host) return null;
    const build = (ctx) => (typeof options.items === "function" ? options.items(ctx) : options.items || []);
    const tools = UI.el("div", { class: "cm-actions", role: "toolbar", "aria-label": T("Chat.MessageActions") });

    if (options.onReact) {
      const react = UI.el("button", { type: "button", class: "cm-action", title: T("Chat.AddReaction"), "aria-label": T("Chat.AddReaction"), text: "😊" });
      react.addEventListener("click", (event) => { event.stopPropagation(); options.onReact(react); });
      tools.appendChild(react);
    }

    const trigger = UI.el("button", {
      type: "button", class: "cm-action cm-more", title: T("Chat.MoreActions"), "aria-label": T("Chat.MoreActions"),
      "aria-haspopup": "menu", "aria-expanded": "false", text: "⋯"
    });
    const reveal = () => { tools.classList.add("show"); row.classList.add("cm-tools-open"); };
    const hide = () => { tools.classList.remove("show"); row.classList.remove("cm-tools-open"); };
    const openFor = (box) => open(trigger, build, { box, row, onClose: hide });
    trigger.addEventListener("click", (event) => {
      event.stopPropagation();
      if (current && current.trigger === trigger) { close(); return; }
      reveal();
      openFor(trigger.getBoundingClientRect());
    });
    tools.appendChild(trigger);
    host.appendChild(tools);
    row.classList.add("cm-has-tools");

    let timer = null;
    let startX = 0;
    let startY = 0;
    let suppressClick = false;
    let lastOpenAt = 0;
    const stopTimer = () => { if (timer) { window.clearTimeout(timer); timer = null; } };

    row.addEventListener("pointerdown", (event) => {
      suppressClick = false; // a new gesture: its own click must not be swallowed
      if (event.pointerType !== "touch" && event.pointerType !== "pen") return;
      const target = event.target;
      if (target && target.closest && target.closest("a, input, textarea, .cm-actions")) return;
      startX = event.clientX;
      startY = event.clientY;
      stopTimer();
      timer = window.setTimeout(() => {
        timer = null;
        suppressClick = true;
        lastOpenAt = Date.now();
        if (navigator.vibrate) navigator.vibrate(10);
        reveal();
        openFor(pointRect(startX, startY));
      }, LONG_PRESS_MS);
    });
    ["pointerup", "pointercancel", "pointerleave"].forEach((name) => row.addEventListener(name, stopTimer));
    row.addEventListener("pointermove", (event) => {
      if (!timer) return;
      if (Math.hypot(event.clientX - startX, event.clientY - startY) > MOVE_TOLERANCE) stopTimer();
    });
    // A long press must not also follow a link, open a thread or pick a reaction.
    row.addEventListener("click", (event) => {
      if (!suppressClick) return;
      suppressClick = false;
      event.preventDefault();
      event.stopPropagation();
    }, true);

    row.addEventListener("contextmenu", (event) => {
      const target = event.target;
      if (target && target.closest && target.closest("a, input, textarea")) return;
      event.preventDefault();
      if (Date.now() - lastOpenAt < 800) return; // the long press already opened it
      lastOpenAt = Date.now();
      reveal();
      openFor(pointRect(event.clientX, event.clientY));
    });

    row.addEventListener("keydown", (event) => {
      if (event.key !== "F10" || !event.shiftKey) return;
      event.preventDefault();
      reveal();
      openFor(trigger.getBoundingClientRect());
    });

    return { tools, trigger, open: () => { reveal(); openFor(trigger.getBoundingClientRect()); }, close };
  }

  /** Swaps a message body for an inline textarea. onCancel re-renders the row. */
  function editInPlace(options) {
    const row = options.row;
    if (!row) return;
    const target = row.querySelector(options.selector || ".cm-body, .cm-bubble");
    if (!target) return;
    const field = UI.el("textarea", { class: "cm-input cm-edit", rows: "2", maxlength: String(options.maxLength || 2000) });
    field.value = options.text || "";
    const save = UI.el("button", { type: "button", class: "btn btn-primary btn-sm", text: T("Chat.Save") });
    const cancel = UI.el("button", { type: "button", class: "btn btn-ghost btn-sm", text: T("Common.Cancel") });
    const box = UI.el("div", { class: "cm-edit-box" }, [field, UI.el("div", { class: "cm-edit-actions" }, [save, cancel])]);
    target.replaceWith(box);
    field.focus();
    field.setSelectionRange(field.value.length, field.value.length);
    cancel.addEventListener("click", () => { if (options.onCancel) options.onCancel(); });
    const submit = async () => {
      const content = field.value.trim();
      if (!content || content === options.text) { if (options.onCancel) options.onCancel(); return; }
      UI.setLoading(save, true, "…");
      try { await options.onSave(content); }
      catch (error) { C.fail(error); UI.setLoading(save, false); }
    };
    save.addEventListener("click", submit);
    field.addEventListener("keydown", (event) => {
      if (event.key === "Enter" && !event.shiftKey) { event.preventDefault(); submit(); }
      if (event.key === "Escape") { event.preventDefault(); if (options.onCancel) options.onCancel(); }
    });
  }

  C.msgMenu = { open, close, attach, editInPlace };
  C.on("ViewChanged", close);
  document.addEventListener("keydown", (event) => { if (event.key === "Escape") close(); });
})();
