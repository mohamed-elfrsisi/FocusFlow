/* Authenticated shell: Slack-style workspace rail + sidebar, notifications, session banner, TeamHub connection. */
(function () {
  "use strict";
  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }


  const page = document.body.dataset.page || "";
  const authMode = document.body.dataset.auth || "required";
  // "workspace" pages (the Teams page) bring their own channel sidebar, so the shell only draws the rail.
  const railOnly = document.body.dataset.shell === "workspace";

  let renderThemeIcon = () => {};

  function applyUserTheme() {
    const accents = {
      purple: { primary: "#611F69", dark: "#7C3085", soft: "#F3E6F5", bg: "#F8F4EC", surface: "#FFFDF8", border: "#E6DEC9" },
      amber: { primary: "#D97706", dark: "#B45309", soft: "#FEF3C7", bg: "#FAF4E8", surface: "#FFFDF7", border: "#E6D6B8" },
      slate: { primary: "#0284C7", dark: "#0369A1", soft: "#E4F0F7", bg: "#F6F5EE", surface: "#FDFCF8", border: "#D7DFD8" },
      mint: { primary: "#16A34A", dark: "#15803D", soft: "#E3F5E8", bg: "#F6F6ED", surface: "#FCFDF8", border: "#D2E0C8" }
    };
    try {
      const name = localStorage.getItem("ff_admin_accent") || "purple";
      const isDark = (localStorage.getItem("ff_admin_theme") || "light") === "dark";
      const p = accents[name] || accents.purple;
      const root = document.documentElement;
      document.body.classList.toggle("user-dark", isDark); document.querySelector('meta[name="theme-color"]')?.setAttribute("content", isDark ? "#1A1D21" : "#F6F4FB");
      root.style.setProperty("--c-primary", p.primary);
      root.style.setProperty("--c-primary-dark", p.dark);
      root.style.setProperty("--c-primary-soft", isDark ? p.primary + "2E" : p.soft);
      if (!isDark) {
        root.style.setProperty("--c-bg", p.bg);
        root.style.setProperty("--c-surface", p.surface);
        root.style.setProperty("--c-border", p.border);
        document.body.style.backgroundColor = p.bg;
      } else {
        root.style.removeProperty("--c-bg");
        root.style.removeProperty("--c-surface");
        root.style.removeProperty("--c-border");
        document.body.style.backgroundColor = "";
      }
      document.body.style.backgroundImage = "none";
    } catch {}
  }

  applyUserTheme();

  if (!window.FocusFlowI18n) {
    const s = document.createElement("script");
    s.src = "/js/i18n.js";
    s.defer = true;
    document.head.appendChild(s);
  }
  let currentUser = Api.getUser();
  const cachedUser = currentUser;
  if (authMode === "guest") {
    Api.get("/auth/me", { allowUnauthorized: true }).then((user) => {
      Api.setUser(user);
      if (document.body.dataset.guestRedirect !== "stay") location.replace("/dashboard");
    }).catch(() => Api.clearSession());
    return;
  }
  if (authMode === "required" && !cachedUser) {
    Api.get("/auth/me", { allowUnauthorized: true }).then((user) => {
      Api.setUser(user);
      currentUser = user;
      addAdminAccess();
      renderMeChip();
      handleFriendLink();
    }).catch(() => {
      location.replace("/login?next=" + encodeURIComponent(location.pathname + location.search));
    });
  }

  function isAdminUser(user) {
    return !!user && String(user.role || "").toLowerCase() === "admin";
  }

  /* ---------------------------------------------------------------- icons */
  const ICONS = {
    home: "M3 10.5 12 3l9 7.5V21a1 1 0 0 1-1 1h-5v-7H9v7H4a1 1 0 0 1-1-1z",
    tasks: "M9 11l3 3L22 4M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11",
    teams: "M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM23 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75",
    dm: "M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z",
    library: "M4 19.5A2.5 2.5 0 0 1 6.5 17H20M4 19.5A2.5 2.5 0 0 0 6.5 22H20V2H6.5A2.5 2.5 0 0 0 4 4.5z",
    focus: "M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20zM12 6v6l4 2",
    profile: "M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2M12 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8z",
    admin: "M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z",
    bell: "M18 8a6 6 0 0 0-12 0c0 7-3 9-3 9h18s-3-2-3-9M13.7 21a2 2 0 0 1-3.4 0",
    globe: "M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm-9.5 10h19M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z",
    sun: "M12 3v2m0 14v2m9-9h-2M5 12H3m15.36-6.36-1.41 1.41M7.05 16.95l-1.41 1.41m12.72 0-1.41-1.41M7.05 7.05 5.64 5.64M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8z",
    moon: "M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z",
    menu: "M4 6h16M4 12h16M4 18h16",
    search: "M21 21l-4.3-4.3M11 18a7 7 0 1 0 0-14 7 7 0 0 0 0 14z",
    compose: "M12 20h9M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4z",
    caret: "M6 9l6 6 6-6",
    plus: "M12 5v14M5 12h14",
    copy: "M9 9h11v11H9zM5 15H4a1 1 0 0 1-1-1V4a1 1 0 0 1 1-1h10a1 1 0 0 1 1 1v1",
    link: "M10 13a5 5 0 0 0 7.07 0l3-3a5 5 0 0 0-7.07-7.07l-1.5 1.5M14 11a5 5 0 0 0-7.07 0l-3 3a5 5 0 0 0 7.07 7.07l1.5-1.5",
    logout: "M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4M16 17l5-5-5-5M21 12H9",
    userPlus: "M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM20 8v6M23 11h-6",
    hash: "M4 9h16M4 15h16M10 3 8 21M16 3l-2 18"
  };

  function svg(path, viewBox) {
    const ns = "http://www.w3.org/2000/svg";
    const node = document.createElementNS(ns, "svg");
    node.setAttribute("viewBox", viewBox || "0 0 24 24");
    node.setAttribute("fill", "none");
    node.setAttribute("stroke", "currentColor");
    node.setAttribute("stroke-width", "2");
    node.setAttribute("stroke-linecap", "round");
    node.setAttribute("stroke-linejoin", "round");
    node.setAttribute("aria-hidden", "true");
    const p = document.createElementNS(ns, "path");
    p.setAttribute("d", path);
    node.appendChild(p);
    return node;
  }
  const icon = (name) => svg(ICONS[name] || ICONS.home);

  /* ------------------------------------------------------------ small utils */
  function myId() {
    const user = currentUser || Api.getUser() || {};
    return user.userId ? String(user.userId) : "";
  }
  function shortId(id) {
    const text = String(id || "");
    return text.length > 14 ? text.slice(0, 6) + "…" + text.slice(-4) : text;
  }
  function friendLink(id) {
    return location.origin + "/friends?add=" + encodeURIComponent(id || myId());
  }
  async function copyText(text, okMessage) {
    try {
      await navigator.clipboard.writeText(text);
      UI.toast(okMessage || T("Common.Copied"), "success");
    } catch {
      // Clipboard API can be unavailable on plain http; fall back to a temporary textarea.
      const area = UI.el("textarea", { style: "position:fixed;opacity:0;pointer-events:none", "aria-hidden": "true" });
      area.value = text;
      document.body.appendChild(area);
      area.select();
      let ok = false;
      try { ok = document.execCommand("copy"); } catch {}
      area.remove();
      UI.toast(ok ? (okMessage || T("Common.Copied")) : T("Common.CopyUnavailable"), ok ? "success" : "error");
    }
  }
  function readJson(storage, key, fallback) {
    try { return JSON.parse(storage.getItem(key) || "null") || fallback; } catch { return fallback; }
  }

  /* ----------------------------------------------------------- nav data cache */
  const CACHE_KEY = "ff_nav_cache_v1";
  const CACHE_TTL = 90 * 1000;
  let navData = readJson(sessionStorage, CACHE_KEY, null) || { teams: [], friends: [], requests: 0, at: 0 };

  async function loadNavData(force) {
    if (!force && navData.at && Date.now() - navData.at < CACHE_TTL) return navData;
    const [teams, friends] = await Promise.allSettled([Api.get("/teams"), Api.get("/friends")]);
    navData = {
      teams: teams.status === "fulfilled" && Array.isArray(teams.value) ? teams.value : navData.teams,
      friends: friends.status === "fulfilled" && friends.value && Array.isArray(friends.value.friends) ? friends.value.friends : navData.friends,
      requests: friends.status === "fulfilled" && friends.value && Array.isArray(friends.value.requests)
        ? friends.value.requests.filter((r) => r.incoming).length : navData.requests,
      at: Date.now()
    };
    try { sessionStorage.setItem(CACHE_KEY, JSON.stringify(navData)); } catch {}
    return navData;
  }

  /* -------------------------------------------------------------- popovers */
  let openPopover = null;
  function closePopover() {
    if (openPopover) { openPopover.remove(); openPopover = null; }
  }
  document.addEventListener("click", (event) => {
    if (openPopover && !openPopover.contains(event.target) && !(openPopover._anchor && openPopover._anchor.contains(event.target))) closePopover();
  });
  document.addEventListener("keydown", (event) => { if (event.key === "Escape") closePopover(); });

  /** items: [{label, icon, href, onClick, danger, hint}] or "-" for a divider. */
  function popover(anchor, items, options) {
    closePopover();
    const pop = UI.el("div", { class: "ff-pop", role: "menu" });
    pop._anchor = anchor;
    if (options && options.title) pop.appendChild(UI.el("div", { class: "ff-pop-title", text: options.title }));
    items.forEach((item) => {
      if (item === "-") { pop.appendChild(UI.el("div", { class: "ff-pop-sep" })); return; }
      const tag = item.href ? "a" : "button";
      const row = UI.el(tag, { class: "ff-pop-item" + (item.danger ? " danger" : ""), role: "menuitem", href: item.href || null, type: item.href ? null : "button" }, [
        UI.el("span", { class: "ff-pop-icon" }, item.icon ? icon(item.icon) : null),
        UI.el("span", { class: "ff-pop-label", text: item.label }),
        item.hint ? UI.el("small", { class: "ff-pop-hint", text: item.hint }) : null
      ]);
      if (item.onClick) row.addEventListener("click", (event) => { event.preventDefault(); closePopover(); item.onClick(); });
      pop.appendChild(row);
    });
    document.body.appendChild(pop);
    const box = anchor.getBoundingClientRect();
    const rtl = document.documentElement.dir === "rtl";
    const width = pop.offsetWidth;
    let left = (options && options.align === "right") ? box.right - width : box.left;
    if (options && options.above) {
      pop.style.top = "auto";
      pop.style.bottom = Math.max(8, window.innerHeight - box.top + 6) + "px";
    } else {
      pop.style.top = Math.max(8, Math.min(window.innerHeight - pop.offsetHeight - 8, box.bottom + 6)) + "px";
    }
    if (rtl && !(options && options.align === "right")) left = box.right - width;
    pop.style.left = Math.max(8, Math.min(window.innerWidth - width - 8, left)) + "px";
    openPopover = pop;
    return pop;
  }

  /* -------------------------------------------------- add people / friend id */
  function identifierFrom(raw) {
    const text = String(raw || "").trim();
    if (!text) return "";
    // Accept a pasted friend link as well as a bare id or @nickname.
    try {
      const url = new URL(text);
      const fromLink = url.searchParams.get("add");
      if (fromLink) return fromLink.trim();
    } catch { /* not a url */ }
    return text.replace(/^@/, "");
  }

  async function sendFriendRequest(identifier) {
    const result = await Api.post("/friends/requests", { identifier });
    navData.at = 0; // refresh sidebar lists on next load
    window.dispatchEvent(new CustomEvent("ff:friends-changed", { detail: result }));
    return result;
  }

  /** One dialog for both directions: send a request by id/nickname, or share my own id and link. */
  function openAddPeople(prefill) {
    const input = UI.el("input", { class: "input", type: "text", maxlength: "450", placeholder: T("People.IdentifierPlaceholder"), "aria-label": T("People.IdentifierLabel"), value: prefill || "" });
    const send = UI.el("button", { class: "btn btn-primary", type: "submit", text: T("People.SendRequest") });
    const form = UI.el("form", { class: "ff-addform" }, [input, send]);
    const status = UI.el("p", { class: "small muted ff-addform-status", "aria-live": "polite" });
    form.addEventListener("submit", async (event) => {
      event.preventDefault();
      const identifier = identifierFrom(input.value);
      if (!identifier) { UI.showFieldError(input, T("People.EnterIdentifier")); return; }
      if (identifier === myId()) { UI.showFieldError(input, T("People.OwnId")); return; }
      UI.setLoading(send, true, T("Common.Sending"));
      try {
        const result = await sendFriendRequest(identifier);
        status.textContent = result && result.name ? T("People.RequestSentTo", result.name) : T("People.RequestSentToThatUser");
        UI.toast(result && result.name ? T("People.FriendRequestSentTo", result.name) : T("People.FriendRequestSentDot"), "success");
        input.value = "";
      } catch (error) {
        UI.toast(error.message, "error");
      } finally {
        UI.setLoading(send, false);
      }
    });

    const mine = UI.el("div", { class: "ff-myid" }, [
      UI.el("div", { class: "ff-myid-label", text: T("People.YourId") }),
      UI.el("code", { class: "ff-myid-code", text: myId() || T("Common.Loading") }),
      UI.el("div", { class: "ff-myid-actions" }, [
        UI.el("button", { class: "btn btn-sm", type: "button", text: T("People.CopyId"), onclick: () => copyText(myId(), T("People.IdCopied")) }),
        UI.el("button", { class: "btn btn-sm btn-primary", type: "button", text: T("People.CopyFriendLink"), onclick: () => copyText(friendLink(), T("People.FriendLinkCopiedLong")) })
      ]),
      UI.el("p", { class: "small muted", text: T("People.ShareHint") })
    ]);
    const body = UI.el("div", { class: "ff-add-people" }, [
      UI.el("h3", { class: "ff-add-title", text: T("People.SendFriendRequestTitle") }),
      UI.el("p", { class: "small muted", text: T("People.PasteOtherHint") }),
      form, status,
      UI.el("hr", { class: "ff-hr" }),
      mine
    ]);
    UI.modal({ title: T("People.AddTitle"), body, size: "lg", actions: [{ label: T("Common.Done"), className: "btn-ghost" }] });
    window.setTimeout(() => input.focus(), 30);
    Api.get("/friends/nickname").then((n) => {
      if (n && n.nickname) mine.insertBefore(UI.el("div", { class: "ff-myid-nick", text: T("People.Nickname", n.nickname) }), mine.children[2]);
    }).catch(() => {});
  }

  /** /anything?add=<userId> — a shared friend link. Ask once, then send. */
  function handleFriendLink() {
    const target = UI.getParam("add");
    if (!target || !myId() || handleFriendLink.done) return;
    handleFriendLink.done = true;
    const clean = () => {
      const url = new URL(location.href);
      url.searchParams.delete("add");
      history.replaceState(null, "", url);
    };
    if (target === myId()) { UI.toast(T("People.OwnFriendLink"), "info"); clean(); return; }
    const body = UI.el("div", { class: "state-panel" }, [
      UI.el("div", { class: "state-icon", "aria-hidden": "true", text: "+" }),
      UI.el("h2", { text: T("People.AddThisPerson") }),
      UI.el("p", { text: T("People.SharedLinkHint") }),
      UI.el("code", { class: "ff-myid-code", text: target })
    ]);
    UI.modal({
      title: T("People.FriendRequest"),
      body,
      onClose: clean,
      actions: [
        { label: T("People.NotNow"), className: "btn-ghost" },
        {
          label: T("People.SendFriendRequestTitle"),
          className: "btn-primary",
          onClick: async ({ button }) => {
            UI.setLoading(button, true, T("Common.Sending"));
            try {
              const result = await sendFriendRequest(target);
              UI.toast(result && result.name ? T("People.FriendRequestSentTo", result.name) : T("People.FriendRequestSentDot"), "success");
            } catch (error) {
              UI.toast(error.message, "error");
              UI.setLoading(button, false);
              return false;
            }
          }
        }
      ]
    });
  }

  /* ------------------------------------------------------------- quick task */
  function openQuickTask() {
    const title = UI.el("input", { class: "input", type: "text", maxlength: "200", placeholder: T("Tasks.WhatNeedsFocus") });
    const priority = UI.el("select", { class: "select" }, ["High", "Medium", "Low"].map((p) => UI.el("option", { value: p, text: T("Common.Priority." + p), selected: p === "Medium" })));
    const due = UI.el("input", { class: "input", type: "date", value: UI.todayDate() });
    const form = UI.el("form", null, [UI.field(T("Tasks.FieldTask"), title), UI.el("div", { class: "ff-grid-2" }, [UI.field(T("Tasks.Priority"), priority), UI.field(T("Tasks.FieldDue"), due)])]);
    form.addEventListener("submit", (event) => event.preventDefault());
    UI.modal({
      title: T("Nav.NewTask"),
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Tasks.AddTask"),
          className: "btn-primary",
          onClick: async ({ button }) => {
            if (!title.value.trim()) { UI.showFieldError(title, T("Tasks.GiveTitle")); return false; }
            UI.setLoading(button, true, T("Common.Adding"));
            try {
              await Api.post("/tasks", { title: title.value.trim(), priority: priority.value, dueDate: due.value || UI.todayDate() });
              UI.toast(T("Tasks.TaskAdded"), "success");
              window.dispatchEvent(new Event("ff:tasks-changed"));
            } catch (error) {
              UI.toast(error.message, "error");
              UI.setLoading(button, false);
              return false;
            }
          }
        }
      ]
    });
    window.setTimeout(() => title.focus(), 30);
  }

  /* --------------------------------------------------------- quick switcher */
  function openQuickSwitcher(extraItems) {
    if (document.querySelector(".ff-qs")) return;
    const items = (Array.isArray(extraItems) ? extraItems : []).concat([
      { label: T("Nav.Dashboard"), hint: T("Nav.Page"), href: "/dashboard", icon: "home" },
      { label: T("Nav.Tasks"), hint: T("Nav.Page"), href: "/tasks", icon: "tasks" },
      { label: T("Nav.StartFocusSession"), hint: T("Nav.Page"), href: "/focus", icon: "focus" },
      { label: T("Nav.Teams"), hint: T("Nav.Page"), href: "/teams", icon: "teams" },
      { label: T("Nav.FriendsAndMessages"), hint: T("Nav.Page"), href: "/friends", icon: "dm" },
      { label: T("Nav.Library"), hint: T("Nav.Page"), href: "/library", icon: "library" },
      { label: T("Nav.Profile"), hint: T("Nav.Page"), href: "/profile", icon: "profile" },
      { label: T("Nav.AddPeopleById"), hint: T("Nav.Action"), icon: "userPlus", run: () => openAddPeople() },
      { label: T("Nav.NewTask"), hint: T("Nav.Action"), icon: "plus", run: openQuickTask }
    ]);
    if (isAdminUser(currentUser)) items.push({ label: T("Nav.AdminConsole"), hint: T("Nav.Page"), href: "/admin", icon: "admin" });
    navData.teams.forEach((team) => items.push({ label: team.name, hint: T("Nav.Team"), href: "/teams?teamId=" + team.teamId, icon: "hash" }));
    navData.friends.forEach((friend) => items.push({ label: friend.name, hint: T("Nav.Message"), href: "/friends?dm=" + encodeURIComponent(friend.userId) + "&name=" + encodeURIComponent(friend.name), icon: "dm" }));

    const input = UI.el("input", { class: "ff-qs-input", type: "search", placeholder: T("Shell.JumpTo"), "aria-label": T("Shell.QuickSwitcher"), autocomplete: "off" });
    const list = UI.el("div", { class: "ff-qs-list", role: "listbox" });
    const box = UI.el("div", { class: "ff-qs-box", role: "dialog", "aria-label": T("Shell.QuickSwitcher") }, [
      UI.el("div", { class: "ff-qs-head" }, [icon("search"), input, UI.el("kbd", { text: "Esc" })]), list
    ]);
    const overlay = UI.el("div", { class: "ff-qs" }, box);
    let active = 0;
    let shown = [];
    function close() { overlay.remove(); document.removeEventListener("keydown", onKey, true); }
    function go(item) {
      close();
      if (item.run) item.run(); else if (item.href) location.href = item.href;
    }
    function render() {
      const term = input.value.trim().toLowerCase();
      shown = items.filter((item) => !term || item.label.toLowerCase().includes(term)).slice(0, 12);
      active = Math.min(active, Math.max(0, shown.length - 1));
      UI.clear(list);
      if (!shown.length) { list.appendChild(UI.el("div", { class: "ff-qs-empty", text: T("Shell.NoMatches") })); return; }
      shown.forEach((item, index) => {
        const row = UI.el("button", { class: "ff-qs-row" + (index === active ? " active" : ""), type: "button", role: "option" }, [
          UI.el("span", { class: "ff-qs-icon" }, icon(item.icon)),
          UI.el("span", { class: "ff-qs-label", text: item.label }),
          UI.el("small", { text: item.hint })
        ]);
        row.addEventListener("click", () => go(item));
        row.addEventListener("mousemove", () => { active = index; list.querySelectorAll(".ff-qs-row").forEach((r, i) => r.classList.toggle("active", i === index)); });
        list.appendChild(row);
      });
    }
    function onKey(event) {
      if (event.key === "Escape") { event.preventDefault(); close(); }
      else if (event.key === "ArrowDown") { event.preventDefault(); active = Math.min(shown.length - 1, active + 1); render(); }
      else if (event.key === "ArrowUp") { event.preventDefault(); active = Math.max(0, active - 1); render(); }
      else if (event.key === "Enter" && shown[active]) { event.preventDefault(); go(shown[active]); }
    }
    input.addEventListener("input", () => { active = 0; render(); });
    overlay.addEventListener("mousedown", (event) => { if (event.target === overlay) close(); });
    document.addEventListener("keydown", onKey, true);
    document.body.appendChild(overlay);
    render();
    input.focus();
    loadNavData(false).catch(() => {});
  }

  document.addEventListener("keydown", (event) => {
    if ((event.ctrlKey || event.metaKey) && String(event.key).toLowerCase() === "k") {
      event.preventDefault();
      openQuickSwitcher();
    }
  });

  /* ------------------------------------------------------------------ nav */
  const RAIL = [
    { page: "dashboard", href: "/dashboard", label: T("Nav.Home"), icon: "home" },
    { page: "tasks", href: "/tasks", label: T("Nav.Tasks"), icon: "tasks" },
    { page: "teams", href: "/teams", label: T("Nav.Teams"), icon: "teams" },
    { page: "friends", href: "/friends", label: T("Nav.DMs"), icon: "dm" },
    { page: "library", href: "/library", label: T("Nav.Library"), icon: "library" },
    { page: "focus", href: "/focus", label: T("Nav.Focus"), icon: "focus" }
  ];

  const MOBILE_TABS = [
    { page: "dashboard", href: "/dashboard", label: T("Nav.Home"), icon: "home" },
    { page: "teams", href: "/teams", label: T("Nav.Teams"), icon: "teams" },
    { page: "friends", href: "/friends", label: T("Nav.DMs"), icon: "dm" },
    { page: "focus", href: "/focus", label: T("Nav.Focus"), icon: "focus" },
    { page: "profile", href: "/profile", label: T("Nav.You"), icon: "profile" }
  ];

  let notifications = [];
  let unreadCount = 0;
  let notifOpen = false;
  let notifPanel = null;
  let teamConnection = null;
  const bannerSessions = new Map();
  const collapsed = readJson(localStorage, "ff_side_collapsed", {});

  function logo(size) {
    const mark = UI.el("span", { class: "logo-mark", "aria-hidden": "true" });
    return mark;
  }

  function railItem(item) {
    const active = page === item.page || (item.page === "teams" && page === "session-room");
    const a = UI.el("a", { class: "ff-rail-item" + (active ? " active" : ""), href: item.href, "aria-current": active ? "page" : null, title: item.label });
    a.appendChild(UI.el("span", { class: "ff-rail-icon" }, icon(item.icon)));
    a.appendChild(UI.el("span", { class: "ff-rail-label", text: item.label }));
    if (item.page === "friends") a.appendChild(UI.el("span", { class: "ff-rail-dot", id: "rail-dm-dot", hidden: true }));
    return a;
  }

  function sideItem(opts) {
    const tag = opts.href ? "a" : "button";
    const node = UI.el(tag, {
      class: "ff-side-item" + (opts.active ? " active" : "") + (opts.className ? " " + opts.className : ""),
      href: opts.href || null,
      type: opts.href ? null : "button",
      "aria-current": opts.active ? "page" : null,
      title: opts.title || null
    }, [
      UI.el("span", { class: "ff-side-ico" }, opts.node || (opts.icon ? icon(opts.icon) : null)),
      UI.el("span", { class: "ff-side-label", text: opts.label }),
      opts.badge ? UI.el("span", { class: "ff-side-badge", text: String(opts.badge) }) : null,
      opts.live ? UI.el("span", { class: "ff-live-pip", title: T("Shell.SessionRunning") }) : null
    ]);
    if (opts.onClick) node.addEventListener("click", (event) => { event.preventDefault(); opts.onClick(event); });
    return node;
  }

  function section(key, title, buildBody) {
    const isCollapsed = !!collapsed[key];
    const head = UI.el("button", { class: "ff-side-section-head", type: "button", "aria-expanded": String(!isCollapsed) }, [
      UI.el("span", { class: "ff-caret" + (isCollapsed ? " closed" : "") }, icon("caret")),
      UI.el("span", { text: title })
    ]);
    const body = UI.el("div", { class: "ff-side-section-body", hidden: isCollapsed });
    buildBody(body);
    head.addEventListener("click", () => {
      collapsed[key] = !collapsed[key];
      try { localStorage.setItem("ff_side_collapsed", JSON.stringify(collapsed)); } catch {}
      body.hidden = !!collapsed[key];
      head.setAttribute("aria-expanded", String(!collapsed[key]));
      head.querySelector(".ff-caret").classList.toggle("closed", !!collapsed[key]);
    });
    return UI.el("section", { class: "ff-side-section", dataset: { key } }, [head, body]);
  }

  function renderTeamsSection(host) {
    UI.clear(host);
    const currentTeam = Number(UI.getParam("teamId")) || null;
    navData.teams.forEach((team) => {
      host.appendChild(sideItem({
        href: "/teams?teamId=" + team.teamId,
        label: team.name,
        node: UI.el("span", { class: "ff-hash", text: "#" }),
        live: team.hasActiveSession,
        active: page === "teams" && currentTeam === team.teamId
      }));
    });
    if (!navData.teams.length) host.appendChild(UI.el("p", { class: "ff-side-empty", text: T("Shell.NoTeams") }));
    host.appendChild(sideItem({ label: T("Nav.CreateTeam"), icon: "plus", className: "ff-add", href: "/teams?action=create" }));
    host.appendChild(sideItem({ label: T("Nav.JoinTeam"), icon: "search", className: "ff-add", href: "/teams?action=join" }));
  }

  function renderDmSection(host) {
    UI.clear(host);
    const friends = navData.friends.slice(0, 10);
    friends.forEach((friend) => {
      const dot = UI.el("span", { class: "ff-presence" + (friend.isOnline ? " on" : "") });
      const avatar = UI.el("span", { class: "ff-dm-avatar" }, [UI.avatarElement({ userId: friend.userId, name: friend.name, avatarUrl: friend.avatarUrl }, "avatar-sm"), dot]);
      host.appendChild(sideItem({
        href: "/friends?dm=" + encodeURIComponent(friend.userId) + "&name=" + encodeURIComponent(friend.name),
        label: friend.name,
        node: avatar,
        className: "ff-dm"
      }));
    });
    if (navData.friends.length > friends.length) {
      host.appendChild(sideItem({ href: "/friends", label: T("Shell.AllFriends", navData.friends.length), icon: "dm", className: "ff-add" }));
    }
    if (!navData.friends.length) host.appendChild(UI.el("p", { class: "ff-side-empty", text: T("Shell.AddFriendToChat") }));
    host.appendChild(sideItem({
      label: T("Shell.AddFriendById"),
      icon: "userPlus",
      className: "ff-add",
      badge: navData.requests || 0,
      onClick: () => openAddPeople()
    }));
  }

  function renderMeChip() {
    const host = document.getElementById("ff-me");
    if (!host) return;
    UI.clear(host);
    const user = currentUser || Api.getUser() || { name: T("Shell.You") };
    const name = user.fullName || user.name || T("Shell.You");
    host.appendChild(UI.el("span", { class: "ff-me-avatar" }, [UI.avatarElement(user, "avatar-sm"), UI.el("span", { class: "ff-presence on" })]));
    host.appendChild(UI.el("span", { class: "ff-me-copy" }, [
      UI.el("strong", { text: name }),
      UI.el("small", { text: T("Shell.Active") })
    ]));
    const id = myId();
    if (id) {
      const idButton = UI.el("button", { class: "ff-me-id", type: "button", title: T("Shell.CopyMyIdHint"), "aria-label": T("Shell.CopyMyId") }, [
        UI.el("code", { text: shortId(id) }), icon("copy")
      ]);
      idButton.addEventListener("click", () => copyText(id, T("Shell.IdCopied")));
      host.appendChild(idButton);
    }
  }

  function workspaceMenu(anchor) {
    const isDark = document.body.classList.contains("user-dark");
    const lang = localStorage.getItem("ff_lang") === "ar" ? "ar" : "en";
    popover(anchor, [
      { label: T("Shell.ProfilePreferences"), icon: "profile", href: "/profile" },
      { label: isDark ? T("Shell.SwitchToLight") : T("Shell.SwitchToDark"), icon: isDark ? "sun" : "moon", onClick: toggleTheme },
      { label: lang === "ar" ? T("Shell.SwitchToEnglish") : "العربية", icon: "globe", onClick: () => window.FocusFlowI18n && window.FocusFlowI18n.toggleLang() },
      "-",
      { label: T("Shell.CopyMyId"), icon: "copy", hint: shortId(myId()), onClick: () => copyText(myId(), T("Shell.IdCopied")) },
      { label: T("Shell.CopyFriendLink"), icon: "link", onClick: () => copyText(friendLink(), T("Shell.FriendLinkCopied")) },
      "-",
      { label: T("Shell.LogOut"), icon: "logout", danger: true, onClick: logoutUser }
    ], { title: "Focus Flow" });
  }

  function composeMenu(anchor) {
    popover(anchor, [
      { label: T("Nav.NewTask"), icon: "tasks", onClick: openQuickTask },
      { label: T("Nav.StartFocusSession"), icon: "focus", href: "/focus" },
      "-",
      { label: T("Shell.AddFriendById"), icon: "userPlus", onClick: () => openAddPeople() },
      { label: T("Nav.CreateTeam"), icon: "plus", href: "/teams?action=create" },
      { label: T("Nav.JoinTeam"), icon: "search", href: "/teams?action=join" }
    ], { title: T("Shell.Create"), align: "right" });
  }

  function toggleTheme() {
    const nextDark = !document.body.classList.contains("user-dark");
    try { localStorage.setItem("ff_admin_theme", nextDark ? "dark" : "light"); } catch {}
    applyUserTheme();
    renderThemeIcon();
  }

  function buildSidebar() {
    const side = UI.el("aside", { class: "ff-sidebar", id: "ff-sidebar", "aria-label": T("Nav.WorkspaceSidebar") });

    const wsButton = UI.el("button", { class: "ff-ws-btn", type: "button", "aria-haspopup": "menu" }, [
      UI.el("span", { class: "ff-ws-name", text: "Focus Flow" }),
      UI.el("span", { class: "ff-ws-caret" }, icon("caret"))
    ]);
    wsButton.addEventListener("click", (event) => { event.stopPropagation(); workspaceMenu(wsButton); });
    const compose = UI.el("button", { class: "ff-compose", type: "button", title: T("Shell.Create"), "aria-label": T("Shell.Create") }, icon("compose"));
    compose.addEventListener("click", (event) => { event.stopPropagation(); composeMenu(compose); });
    side.appendChild(UI.el("div", { class: "ff-side-head" }, [wsButton, compose]));

    const search = UI.el("button", { class: "ff-search", type: "button" }, [
      icon("search"), UI.el("span", { text: T("Shell.Search") }), UI.el("kbd", { text: "Ctrl K" })
    ]);
    search.addEventListener("click", () => openQuickSwitcher());
    side.appendChild(UI.el("div", { class: "ff-search-wrap" }, search));

    const scroll = UI.el("div", { class: "ff-side-scroll" });
    scroll.appendChild(UI.el("div", { class: "ff-side-group" }, [
      sideItem({ href: "/dashboard", label: T("Nav.Dashboard"), icon: "home", active: page === "dashboard" }),
      sideItem({ href: "/tasks", label: T("Nav.MyTasks"), icon: "tasks", active: page === "tasks" }),
      sideItem({ href: "/focus", label: T("Nav.FocusSessions"), icon: "focus", active: page === "focus" }),
      sideItem({ href: "/library", label: T("Nav.Library"), icon: "library", active: page === "library" }),
      sideItem({ href: "/friends", label: T("Nav.Friends"), icon: "dm", active: page === "friends", badge: navData.requests || 0 })
    ]));
    scroll.appendChild(section("teams", T("Nav.Teams"), renderTeamsSection));
    scroll.appendChild(section("dms", T("Nav.DirectMessages"), renderDmSection));
    scroll.appendChild(UI.el("div", { id: "ff-manage-slot" }));
    side.appendChild(scroll);

    side.appendChild(UI.el("div", { class: "ff-side-foot", id: "ff-me" }));
    return side;
  }

  function buildRail() {
    const rail = UI.el("nav", { class: "ff-rail", "aria-label": T("Nav.MainNavigation") });
    const main = UI.el("div", { class: "ff-rail-main" });
    RAIL.forEach((item) => main.appendChild(railItem(item)));
    rail.appendChild(main);

    const foot = UI.el("div", { class: "ff-rail-foot" });
    const langBtn = UI.el("button", { class: "ff-rail-btn", type: "button", "data-ff-lang-toggle": "true", title: T("Shell.SwitchLanguage") });
    langBtn.appendChild(icon("globe"));
    langBtn.appendChild(UI.el("span", { class: "ff-rail-btn-text", "data-lang-label": "true", text: (localStorage.getItem("ff_lang") === "ar" ? "EN" : "AR") }));
    langBtn.addEventListener("click", () => { if (window.FocusFlowI18n) window.FocusFlowI18n.toggleLang(); });

    const themeBtn = UI.el("button", { class: "ff-rail-btn", type: "button", title: T("Shell.ToggleTheme"), "aria-label": T("Shell.ToggleThemeShort") });
    renderThemeIcon = () => {
      UI.clear(themeBtn);
      themeBtn.appendChild(icon(document.body.classList.contains("user-dark") ? "sun" : "moon"));
    };
    renderThemeIcon();
    themeBtn.addEventListener("click", toggleTheme);

    const bell = UI.el("button", { class: "ff-rail-btn", type: "button", id: "notif-toggle", "aria-label": T("Shell.Notifications"), "aria-expanded": "false", title: T("Shell.Activity") });
    bell.appendChild(icon("bell"));
    bell.appendChild(UI.el("span", { class: "nav-badge", id: "notif-badge", hidden: true }));
    bell.addEventListener("click", (event) => { event.stopPropagation(); toggleNotifications(); });

    foot.appendChild(bell);
    foot.appendChild(themeBtn);
    foot.appendChild(langBtn);
    const avatarButton = UI.el("button", { class: "ff-rail-avatar", type: "button", id: "nav-avatar", "aria-label": T("Nav.OpenProfile"), title: T("Nav.Profile") });
    avatarButton.appendChild(UI.avatarElement(currentUser || { name: T("Shell.You") }, ""));
    avatarButton.appendChild(UI.el("span", { class: "ff-presence on" }));
    avatarButton.addEventListener("click", () => { location.href = "/profile"; });
    foot.appendChild(avatarButton);
    rail.appendChild(foot);
    return rail;
  }

  function buildTabbar() {
    const bar = UI.el("nav", { class: "m-tabbar", "aria-label": T("Nav.Main") });
    MOBILE_TABS.forEach((tab) => {
      const active = page === tab.page || (tab.page === "teams" && page === "session-room");
      const link = UI.el("a", {
        class: "m-tab" + (active ? " active" : ""),
        href: tab.href,
        "aria-current": active ? "page" : null
      });
      link.appendChild(UI.el("span", { class: "m-tab-ico" }, icon(tab.icon)));
      link.appendChild(UI.el("span", { class: "m-tab-label", text: tab.label }));
      if (tab.page === "activity") {
        link.appendChild(UI.el("span", { class: "nav-badge", id: "m-notif-badge", hidden: true }));
        link.addEventListener("click", (event) => {
          event.preventDefault();
          event.stopPropagation(); // or the outside-click handler closes it at once
          if (window.MobileNav) window.MobileNav.openActivity();
          else toggleNotifications(true);
        });
      }
      bar.appendChild(link);
    });
    document.body.appendChild(bar);
    const top = UI.el("button", { class: "ff-topbell", type: "button", id: "top-bell", "aria-label": T("Shell.Notifications") });
    top.appendChild(icon("bell"));
    top.appendChild(UI.el("span", { class: "nav-badge", id: "top-notif-badge", hidden: true }));
    top.addEventListener("click", (event) => {
      event.stopPropagation();
      if (window.matchMedia("(max-width:900px)").matches && window.MobileNav) window.MobileNav.openActivity();
      else toggleNotifications();
    });
    document.body.appendChild(top);
  }

  function buildNav() {
    const placeholder = document.getElementById("app-nav");
    if (!placeholder) return;
    const nav = UI.el("div", { class: "ff-nav", id: "ff-nav" });
    nav.appendChild(buildRail());
    if (!railOnly) nav.appendChild(buildSidebar());
    placeholder.replaceWith(nav);
    document.body.classList.add("has-app-nav");
    if (!railOnly) document.body.classList.add("has-ff-sidebar");

    buildTabbar();

    // Mobile: branded slim top bar with a menu button; the sidebar becomes a drawer.
    if (!railOnly) {
      const pageTitles = {
        dashboard: T("Nav.Home"),
        tasks: T("Nav.MyTasks"),
        teams: T("Nav.Teams"),
        friends: T("Nav.Messages"),
        library: T("Nav.Library"),
        focus: T("Nav.Focus"),
        profile: T("Nav.Profile"),
        "session-room": T("Nav.Session"),
        "team-room": T("Nav.TeamRoom")
      };
      const bar = UI.el("div", { class: "ff-mobilebar" }, [
        UI.el("button", { class: "ff-mobile-menu", type: "button", id: "nav-toggle", "aria-label": T("Nav.OpenMenu"), "aria-expanded": "false" }, icon("menu")),
        UI.el("a", { class: "ff-mobile-brand", href: "/dashboard", "aria-label": "Focus Flow — " + (pageTitles[page] || T("Nav.Home")) }, [
          UI.el("img", { src: "/favicon-512x512.png", width: "26", height: "26", alt: "" }),
          UI.el("span", { text: pageTitles[page] || "Focus Flow" })
        ]),
        UI.el("button", { class: "ff-mobile-search", type: "button", "aria-label": T("Shell.SearchShort") }, icon("search"))
      ]);
      bar.querySelector(".ff-mobile-search").addEventListener("click", () => openQuickSwitcher());
      nav.insertAdjacentElement("afterend", bar);
      const backdrop = UI.el("div", { class: "ff-drawer-backdrop", id: "ff-drawer-backdrop" });
      document.body.appendChild(backdrop);
      const toggleDrawer = (open) => {
        const next = typeof open === "boolean" ? open : !document.body.classList.contains("ff-drawer-open");
        document.body.classList.toggle("ff-drawer-open", next);
        bar.querySelector(".ff-mobile-menu").setAttribute("aria-expanded", String(next));
      };
      bar.querySelector(".ff-mobile-menu").addEventListener("click", () => toggleDrawer());
      backdrop.addEventListener("click", () => toggleDrawer(false));
      document.addEventListener("keydown", (event) => {
        if (event.key === "Escape" && document.body.classList.contains("ff-drawer-open")) toggleDrawer(false);
      });
    }

    renderMeChip();
    const refresh = () => {
      const side = document.getElementById("ff-sidebar");
      if (side) {
        const teamsBody = side.querySelector('[data-key="teams"] .ff-side-section-body');
        const dmBody = side.querySelector('[data-key="dms"] .ff-side-section-body');
        if (teamsBody) renderTeamsSection(teamsBody);
        if (dmBody) renderDmSection(dmBody);
      }
      const dot = document.getElementById("rail-dm-dot");
      if (dot) dot.hidden = !navData.requests;
    };
    refresh();
    loadNavData(false).then(refresh).catch(() => {});
    window.addEventListener("ff:friends-changed", () => loadNavData(true).then(refresh).catch(() => {}));
  }

  function addAdminAccess() {
    if (!isAdminUser(currentUser)) return;
    const foot = document.querySelector(".ff-rail-foot");
    if (foot && !foot.querySelector(".ff-rail-admin")) {
      const link = UI.el("a", { class: "ff-rail-btn ff-rail-admin", href: "/admin", title: T("Nav.OpenAdmin"), "aria-label": T("Nav.OpenAdmin"), id: "nav-admin-quick" }, icon("admin"));
      foot.insertBefore(link, foot.firstChild);
    }
    const slot = document.getElementById("ff-manage-slot");
    if (slot && !slot.children.length) {
      slot.appendChild(UI.el("div", { class: "ff-side-label-row", text: T("Nav.Manage") }));
      slot.appendChild(sideItem({ href: "/admin", label: T("Nav.AdminConsole"), icon: "admin", className: "ff-admin" }));
    }
  }

  function logoutUser() {
    if (teamConnection) teamConnection.stop().catch(() => {});
    Api.post("/auth/logout", null, { allowUnauthorized: true }).catch(() => {}).finally(() => {
      Api.clearSession();
      try { sessionStorage.removeItem(CACHE_KEY); } catch {}
      location.href = "/login";
    });
  }

  async function refreshUser() {
    try {
      const profile = await Api.get("/profile");
      currentUser = {
        userId: profile.userId,
        name: profile.fullName,
        fullName: profile.fullName,
        email: profile.email,
        profileImageUrl: profile.profileImageUrl,
        role: profile.role || (currentUser && currentUser.role)
      };
      Api.setUser(currentUser);
      addAdminAccess();
      const button = document.getElementById("nav-avatar");
      if (button) {
        UI.clear(button);
        button.appendChild(UI.avatarElement(currentUser, ""));
        button.appendChild(UI.el("span", { class: "ff-presence on" }));
      }
      renderMeChip();
      handleFriendLink();
    } catch {
      /* API errors are handled globally */
    }
  }

  /* --------------------------------------------------------- notifications */
  function ensureNotifPanel() {
    if (notifPanel) return notifPanel;
    notifPanel = UI.el("div", { class: "notif-panel", role: "dialog", "aria-label": T("Shell.Notifications") });
    const back = UI.el("button", { class: "m-notif-back", type: "button", "aria-label": T("Shell.CloseActivity") }, icon("caret"));
    back.addEventListener("click", () => {
      if (window.MobileNav && window.MobileNav.closeActivity) window.MobileNav.closeActivity();
      else closeNotifications();
    });
    const head = UI.el("div", { class: "notif-head" }, [
      back,
      UI.el("h3", { text: T("Shell.Activity") }),
      (() => {
        const mark = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: T("Shell.MarkAllRead") });
        mark.addEventListener("click", async () => {
          try {
            await Api.post("/notifications/read-all");
            notifications = notifications.map((n) => Object.assign({}, n, { isRead: true }));
            unreadCount = 0;
            renderNotifications();
            updateBadge();
          } catch (error) {
            UI.toast(error.message, "error");
          }
        });
        return mark;
      })()
    ]);
    notifPanel.appendChild(head);
    notifPanel.appendChild(UI.el("div", { class: "notif-list", id: "notif-list" }));
    document.body.appendChild(notifPanel);
    return notifPanel;
  }

  function updateBadge() {
    ["notif-badge", "m-notif-badge", "top-notif-badge"].forEach((id) => {
      const badge = document.getElementById(id);
      if (!badge) return;
      if (unreadCount > 0) {
        badge.textContent = unreadCount > 9 ? "9+" : String(unreadCount);
        badge.hidden = false;
      } else {
        badge.hidden = true;
      }
    });
  }

  function notificationLink(notification) {
    if (notification.notifType === "SessionStarted" && notification.referenceId) {
      return "/session-room?sessionId=" + notification.referenceId;
    }
    if (["DirectMessage", "FriendRequest", "FriendAccepted"].includes(notification.notifType)) {
      return "/friends";
    }
    if (["Mention", "ThreadReply", "SpamMuted"].includes(notification.notifType) && notification.referenceId) {
      return "/teams?teamId=" + notification.referenceId;
    }
    if (notification.referenceId) {
      return "/team-room?teamId=" + notification.referenceId;
    }
    return "/teams";
  }

  function renderNotifications() {
    const list = document.getElementById("notif-list");
    if (!list) return;
    UI.clear(list);
    if (!notifications.length) {
      list.appendChild(UI.el("div", { class: "notif-empty", text: T("Shell.NoNotifications") }));
      return;
    }
    notifications.forEach((notification) => {
      const item = UI.el("button", { class: "notif-item " + (notification.isRead ? "read" : "unread"), type: "button" });
      item.appendChild(UI.el("span", { class: "notif-dot", "aria-hidden": "true" }));
      item.appendChild(UI.el("span", { class: "notif-text" }, [
        UI.el("span", { text: notification.message }),
        UI.el("span", { class: "notif-time", text: UI.relativeTime(notification.createdAt) })
      ]));
      item.addEventListener("click", async () => {
        if (!notification.isRead) {
          try {
            await Api.post("/notifications/" + notification.notificationId + "/read");
            notification.isRead = true;
            unreadCount = Math.max(0, unreadCount - 1);
            updateBadge();
          } catch {
            /* navigation is more important */
          }
        }
        location.href = notificationLink(notification);
      });
      list.appendChild(item);
    });
  }

  async function loadNotifications() {
    try {
      notifications = await Api.get("/notifications?unreadOnly=false");
      unreadCount = notifications.filter((n) => !n.isRead).length;
      updateBadge();
      renderNotifications();
    } catch {
      /* non-blocking */
    }
  }

  async function toggleNotifications(force) {
    const panel = ensureNotifPanel();
    const bell = document.getElementById("notif-toggle");
    const shouldOpen = typeof force === "boolean" ? force : !notifOpen;
    if (!shouldOpen) {
      closeNotifications();
      return;
    }
    notifOpen = true;
    panel.style.display = "block";
    if (bell) bell.setAttribute("aria-expanded", "true");
    await loadNotifications();
  }

  function closeNotifications() {
    notifOpen = false;
    document.body.classList.remove("m-activity-open");
    if (notifPanel) notifPanel.style.display = "none";
    const bell = document.getElementById("notif-toggle");
    if (bell) bell.setAttribute("aria-expanded", "false");
  }

  document.addEventListener("click", (event) => {
    const bell = document.getElementById("notif-toggle");
    if (notifOpen && notifPanel && !notifPanel.contains(event.target) && !(bell && bell.contains(event.target))) {
      closeNotifications();
    }
  });

  /* ---------------------------------------------------- live session banner */
  function bannerContainer() {
    let container = document.getElementById("session-banners");
    if (!container) {
      container = UI.el("div", { id: "session-banners" });
      const anchor = document.querySelector(".ff-mobilebar") || document.querySelector(".ff-nav");
      if (anchor && anchor.parentElement) anchor.insertAdjacentElement("afterend", container);
      else document.body.prepend(container);
    }
    return container;
  }

  function showSessionBanner(payload, dismissible) {
    if (!payload || !payload.sessionId) return;
    if (bannerSessions.has(payload.sessionId)) return;
    if (railOnly) return;
    if (page === "session-room" && String(UI.getParam("sessionId")) === String(payload.sessionId)) return;
    const container = bannerContainer();
    const starter = payload.startedByName || T("Shell.Someone");
    const bannerText = payload.teamName
      ? T("Shell.SessionStartedIn", starter, payload.teamName)
      : T("Shell.SessionStarted", starter);
    const banner = UI.el("div", { class: "session-banner", role: "status" }, [
      UI.el("span", { text: bannerText }),
      UI.el("a", { href: "/session-room?sessionId=" + payload.sessionId, text: T("Shell.EnterSession") })
    ]);
    if (dismissible) {
      const dismiss = UI.el("button", { type: "button", text: T("Shell.Dismiss"), "aria-label": T("Shell.DismissBanner") });
      dismiss.addEventListener("click", () => {
        bannerSessions.delete(payload.sessionId);
        banner.remove();
      });
      banner.appendChild(dismiss);
    }
    container.appendChild(banner);
    bannerSessions.set(payload.sessionId, banner);
  }

  async function checkActiveSessions() {
    if (page === "session-room" || page === "focus") return;
    try {
      const teams = navData.teams.length && Date.now() - navData.at < CACHE_TTL ? navData.teams : await Api.get("/teams");
      teams.filter((team) => team.hasActiveSession && team.activeSessionId).slice(0, 2).forEach((team) => {
        showSessionBanner({
          teamId: team.teamId,
          teamName: team.name,
          sessionId: team.activeSessionId,
          startedByName: T("Shell.Ateammate")
        }, true);
      });
    } catch {
      /* non-blocking */
    }
  }

  function connectTeamHub() {
    if (typeof signalR === "undefined") return;
    teamConnection = new signalR.HubConnectionBuilder()
      .withUrl("/hubs/team")
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    teamConnection.on("SessionStarted", (payload) => {
      if (payload) showSessionBanner(payload, true);
    });
    teamConnection.on("NotificationReceived", (notification) => {
      if (!notification) return;
      notifications.unshift(notification);
      if (!notification.isRead) unreadCount += 1;
      updateBadge();
      if (notifOpen) renderNotifications();
      UI.toast(notification.message, "info");
      if (["FriendRequest", "FriendAccepted"].includes(notification.notifType)) {
        window.dispatchEvent(new CustomEvent("ff:friends-changed"));
      }
    });
    teamConnection.on("MemberJoined", () => { /* team room handles this */ });
    teamConnection.on("JoinRequestReceived", (request) => {
      if (request) UI.toast(T("Shell.JoinRequestToast", request.name || T("Shell.Someone")), "info");
    });
    teamConnection.onreconnecting(() => {
      const bar = document.getElementById("reconnect-bar");
      if (bar) bar.classList.add("show");
    });
    teamConnection.onreconnected(() => {
      const bar = document.getElementById("reconnect-bar");
      if (bar) bar.classList.remove("show");
    });
    teamConnection.start().catch(() => { /* banner is optional */ });
  }

  window.addEventListener("ff:theme-change", () => {
    applyUserTheme();
    renderThemeIcon();
  });

  buildNav();
  addAdminAccess();
  refreshUser();
  loadNotifications();
  checkActiveSessions();
  connectTeamHub();
  if (currentUser) handleFriendLink();

  window.toggleNotifications = toggleNotifications;

  window.App = {
    refreshUser,
    loadNotifications,
    logoutUser,
    showSessionBanner,
    openAddPeople,
    openQuickTask,
    openQuickSwitcher,
    popover,
    copyText,
    friendLink,
    shortId,
    sendFriendRequest,
    loadNavData,
    setTheme(theme) {
      try { localStorage.setItem("ff_admin_theme", theme === "dark" ? "dark" : "light"); } catch {}
      window.dispatchEvent(new Event("ff:theme-change"));
    },
    setLanguage(lang) {
      if (window.FocusFlowI18n) window.FocusFlowI18n.applyLang(lang === "ar" ? "ar" : "en");
      location.reload();
    },
    get currentUser() { return currentUser; },
    get teamConnection() { return teamConnection; }
  };
})();
