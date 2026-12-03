/* Shared UI helpers. All user-provided text is inserted with textContent. */
(function () {
  "use strict";

  const avatarCache = new Map();

  function $(selector, root) {
    return (root || document).querySelector(selector);
  }

  function $$(selector, root) {
    return Array.from((root || document).querySelectorAll(selector));
  }

  function el(tag, attrs, children) {
    const node = document.createElement(tag);
    if (attrs) {
      Object.entries(attrs).forEach(([key, value]) => {
        if (value === null || value === undefined || value === false) return;
        if (key === "class") node.className = value;
        else if (key === "text") node.textContent = value;
        else if (key === "dataset") Object.assign(node.dataset, value);
        else if (key.startsWith("on") && typeof value === "function") node.addEventListener(key.slice(2), value);
        else if (key === "html") node.innerHTML = value;
        else if (value === true) node.setAttribute(key, "");
        else node.setAttribute(key, value);
      });
    }
    if (children !== undefined && children !== null) {
      const list = Array.isArray(children) ? children : [children];
      list.forEach((child) => {
        if (child === null || child === undefined || child === false) return;
        node.appendChild(typeof child === "string" || typeof child === "number" ? document.createTextNode(String(child)) : child);
      });
    }
    return node;
  }

  function clear(node) {
    if (node) node.replaceChildren();
    return node;
  }

  function getParam(name) {
    return new URLSearchParams(location.search).get(name);
  }

  function toast(message, type = "info", timeout = 4000) {
    let stack = $(".toast-stack");
    if (!stack) {
      stack = el("div", { class: "toast-stack", "aria-live": "polite" });
      document.body.appendChild(stack);
    }
    const node = el("div", { class: "toast " + type, role: "status" }, message);
    stack.appendChild(node);
    window.setTimeout(() => {
      node.style.opacity = "0";
      node.style.transition = "opacity .2s";
      window.setTimeout(() => node.remove(), 220);
    }, timeout);
  }

  function setLoading(button, loading, label) {
    if (!button) return;
    if (loading) {
      button.dataset.originalText = button.textContent;
      button.disabled = true;
      button.replaceChildren(el("span", { class: "spinner spinner-light" }), el("span", { text: label || "Please wait…" }));
    } else {
      button.disabled = false;
      button.textContent = button.dataset.originalText || label || "Done";
    }
  }

  function modal(options) {
    const backdrop = el("div", { class: "modal-backdrop", role: "presentation" });
    const dialog = el("div", {
      class: "modal " + (options.size === "lg" ? "modal-lg" : ""),
      role: "dialog",
      "aria-modal": "true",
      "aria-label": options.title || "Dialog"
    });
    const closeButton = el("button", { class: "modal-close", type: "button", "aria-label": "Close dialog" }, "×");
    const header = el("div", { class: "modal-header" }, [
      el("h2", { text: options.title || "" }),
      closeButton
    ]);
    const body = el("div", { class: "modal-body" });
    if (options.body) body.appendChild(options.body);
    const footer = el("div", { class: "modal-footer" });
    (options.actions || []).forEach((action) => {
      const button = el("button", {
        class: "btn " + (action.className || "btn-primary"),
        type: "button",
        text: action.label
      }, null);
      button.addEventListener("click", async () => {
        if (action.onClick) {
          const result = await action.onClick({ close, button });
          if (result === false) return;
        }
        if (action.close !== false) close();
      });
      footer.appendChild(button);
    });
    dialog.appendChild(header);
    dialog.appendChild(body);
    if (footer.children.length) dialog.appendChild(footer);
    backdrop.appendChild(dialog);

    let previousFocus = document.activeElement;
    function close() {
      document.removeEventListener("keydown", onKey);
      backdrop.remove();
      if (previousFocus && previousFocus.focus) previousFocus.focus();
      if (options.onClose) options.onClose();
    }
    function onKey(event) {
      if (event.key === "Escape") close();
      if (event.key === "Tab") {
        const focusable = $$("button, [href], input, select, textarea, [tabindex]:not([tabindex='-1'])", dialog)
          .filter((n) => !n.disabled && n.offsetParent !== null);
        if (!focusable.length) return;
        const first = focusable[0];
        const last = focusable[focusable.length - 1];
        if (event.shiftKey && document.activeElement === first) {
          event.preventDefault();
          last.focus();
        } else if (!event.shiftKey && document.activeElement === last) {
          event.preventDefault();
          first.focus();
        }
      }
    }

    closeButton.addEventListener("click", close);
    backdrop.addEventListener("mousedown", (event) => {
      if (event.target === backdrop) close();
    });
    document.addEventListener("keydown", onKey);
    document.body.appendChild(backdrop);
    window.setTimeout(() => {
      const focusable = dialog.querySelector("input, select, textarea, button.btn-primary");
      if (focusable) focusable.focus();
    }, 20);

    return { close, body, dialog, footer };
  }

  function confirmDialog(options) {
    return new Promise((resolve) => {
      let settled = false;
      const controller = modal({
        title: options.title || "Are you sure?",
        body: el("p", { class: "muted", text: options.message || "" }),
        actions: [
          { label: options.cancelLabel || "Cancel", className: "btn-ghost", onClick: () => { settled = true; resolve(false); } },
          {
            label: options.confirmLabel || "Confirm",
            className: options.danger === false ? "btn-primary" : "btn-danger",
            onClick: () => { settled = true; resolve(true); }
          }
        ],
        onClose: () => { if (!settled) resolve(false); }
      });
      return controller;
    });
  }

  function formatDate(value) {
    if (!value) return "";
    const date = typeof value === "string" && /^\d{4}-\d{2}-\d{2}$/.test(value)
      ? new Date(value + "T00:00:00")
      : new Date(value);
    if (Number.isNaN(date.getTime())) return "";
    return date.toLocaleDateString(undefined, { month: "short", day: "numeric" });
  }

  function formatDateLong(value) {
    if (!value) return "";
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return "";
    return date.toLocaleDateString(undefined, { weekday: "short", month: "short", day: "numeric" });
  }

  function formatDateTime(value) {
    if (!value) return "";
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return "";
    return date.toLocaleString(undefined, { month: "short", day: "numeric", hour: "numeric", minute: "2-digit" });
  }

  function formatTime(value) {
    if (!value) return "";
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return "";
    return date.toLocaleTimeString(undefined, { hour: "numeric", minute: "2-digit" });
  }

  function relativeTime(value) {
    if (!value) return "";
    const date = new Date(value);
    const diff = Date.now() - date.getTime();
    if (Number.isNaN(diff)) return "";
    const minutes = Math.round(diff / 60000);
    if (minutes < 1) return "just now";
    if (minutes < 60) return minutes + "m ago";
    const hours = Math.round(minutes / 60);
    if (hours < 24) return hours + "h ago";
    const days = Math.round(hours / 24);
    if (days < 7) return days + "d ago";
    return formatDate(value);
  }

  function formatBytes(bytes) {
    if (!bytes && bytes !== 0) return "";
    if (bytes < 1024) return bytes + " B";
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + " KB";
    return (bytes / (1024 * 1024)).toFixed(1) + " MB";
  }

  function formatDuration(totalSeconds) {
    const seconds = Math.max(0, Math.round(totalSeconds));
    const hours = Math.floor(seconds / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    const rest = seconds % 60;
    if (hours > 0) return hours + ":" + String(minutes).padStart(2, "0") + ":" + String(rest).padStart(2, "0");
    return String(minutes).padStart(2, "0") + ":" + String(rest).padStart(2, "0");
  }

  function initials(name) {
    const parts = String(name || "?").trim().split(/\s+/).filter(Boolean);
    if (!parts.length) return "?";
    return (parts[0][0] + (parts.length > 1 ? parts[parts.length - 1][0] : "")).toUpperCase();
  }

  function avatarElement(user, sizeClass) {
    const name = (user && (user.name || user.fullName)) || "?";
    const userId = user && (user.userId || user.id);
    const url = user && (user.avatarUrl || user.profileImageUrl);
    const size = sizeClass || "";
    const fallback = () => el("span", { class: "avatar " + size, "aria-hidden": "true", title: name }, initials(name));
    if (!url) return fallback();

    const img = el("img", { class: "avatar " + size, alt: "", title: name });
    const cacheKey = (userId || name) + "|" + url;
    if (avatarCache.has(cacheKey)) {
      img.src = avatarCache.get(cacheKey);
      return img;
    }

    const placeholder = fallback();
    const path = url.startsWith("/api") ? url.slice(4) : url;
    Api.fetchBlob(path)
      .then((blob) => {
        const objectUrl = URL.createObjectURL(blob);
        avatarCache.set(cacheKey, objectUrl);
        img.src = objectUrl;
        if (placeholder.isConnected) placeholder.replaceWith(img);
      })
      .catch(() => { /* keep initials */ });
    img.addEventListener("error", () => {
      if (img.isConnected) img.replaceWith(fallback());
    });
    return placeholder;
  }

  function invalidateAvatarCache() {
    avatarCache.clear();
  }

  function rankBadge(rank) {
    const badge = el("span", { class: "rank-badge rank-" + (rank <= 3 ? rank : "plain"), text: String(rank) });
    if (rank === 1) badge.title = "Gold";
    if (rank === 2) badge.title = "Silver";
    if (rank === 3) badge.title = "Bronze";
    return badge;
  }

  function priorityClass(priority) {
    return String(priority || "").toLowerCase();
  }

  function priorityChip(priority) {
    const value = String(priority || "Medium");
    return el("span", { class: "priority " + priorityClass(value), text: value });
  }

  function emptyState(icon, title, text, action) {
    const wrap = el("div", { class: "empty" }, [
      el("div", { class: "empty-icon", "aria-hidden": "true", text: icon || "○" }),
      el("h3", { text: title || "Nothing here yet" }),
      text ? el("p", { text }) : null
    ]);
    if (action) {
      const button = el("button", { class: "btn btn-primary btn-sm", type: "button", text: action.label });
      button.addEventListener("click", action.onClick);
      wrap.appendChild(button);
    }
    return wrap;
  }

  function loadingBlock(text) {
    return el("div", { class: "loading-center" }, [
      el("span", { class: "spinner", "aria-hidden": "true" }),
      el("span", { text: text || "Loading…" })
    ]);
  }

  function errorBlock(message, retry) {
    const wrap = el("div", { class: "empty" }, [
      el("div", { class: "empty-icon", "aria-hidden": "true", text: "!" }),
      el("h3", { text: "Could not load this" }),
      el("p", { text: message || "Please try again." })
    ]);
    if (retry) {
      const button = el("button", { class: "btn btn-sm", type: "button", text: "Try again" });
      button.addEventListener("click", retry);
      wrap.appendChild(button);
    }
    return wrap;
  }

  function debounce(fn, delay) {
    let timer = null;
    return function (...args) {
      window.clearTimeout(timer);
      timer = window.setTimeout(() => fn.apply(this, args), delay);
    };
  }

  function field(labelText, input, hint) {
    const id = input.id || "f" + Math.random().toString(36).slice(2);
    input.id = id;
    const wrap = el("div", { class: "field" });
    wrap.appendChild(el("label", { for: id, text: labelText }));
    wrap.appendChild(input);
    if (hint) wrap.appendChild(el("div", { class: "hint", text: hint }));
    return wrap;
  }

  function showFieldError(input, message) {
    input.classList.add("invalid");
    const parent = input.closest(".field") || input.parentElement;
    let error = parent && parent.querySelector(".field-error");
    if (!error) {
      error = el("div", { class: "field-error" });
      parent.appendChild(error);
    }
    error.textContent = message;
  }

  function clearFieldErrors(root) {
    $$(".invalid", root).forEach((n) => n.classList.remove("invalid"));
    $$(".field-error", root).forEach((n) => n.remove());
  }

  function showFormError(container, message) {
    if (!container) return;
    let alert = container.querySelector(".form-alert");
    if (!alert) {
      alert = el("div", { class: "alert alert-error form-alert", role: "alert" });
      container.prepend(alert);
    }
    alert.textContent = message;
  }

  function clearFormError(container) {
    if (!container) return;
    const alert = container.querySelector(".form-alert");
    if (alert) alert.remove();
  }

  function groupTasks(tasks) {
    const groups = { High: [], Medium: [], Low: [] };
    tasks.forEach((task) => {
      const key = groups[task.priority] ? task.priority : "Medium";
      groups[key].push(task);
    });
    return groups;
  }

  function groupSessionTasks(tasks) {
    const groups = { High: [], Medium: [], Low: [] };
    (tasks || []).forEach((task) => {
      const key = groups[task.priority] ? task.priority : "Medium";
      groups[key].push(task);
    });
    return groups;
  }

  function dateInputValue(date) {
    const d = date || new Date();
    const offset = d.getTimezoneOffset();
    return new Date(d.getTime() - offset * 60000).toISOString().slice(0, 10);
  }

  function todayDate() {
    return dateInputValue(new Date());
  }

  window.UI = {
    $, $$, el, clear, getParam, toast, setLoading, modal, confirmDialog,
    formatDate, formatDateLong, formatDateTime, formatTime, relativeTime, formatBytes, formatDuration,
    initials, avatarElement, invalidateAvatarCache, rankBadge, priorityClass, priorityChip,
    emptyState, loadingBlock, errorBlock, debounce, field, showFieldError, clearFieldErrors,
    showFormError, clearFormError, groupTasks, groupSessionTasks, dateInputValue, todayDate
  };
})();
