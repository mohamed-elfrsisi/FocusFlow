/* Focus Flow admin console. Privileged data and mutations are enforced by the API. */
(function () {
  "use strict";

  const $ = (selector, root) => (root || document).querySelector(selector);
  const $$ = (selector, root) => Array.from((root || document).querySelectorAll(selector));
  const NF = new Intl.NumberFormat();

  const titles = {
    overview: ["Overview", "Operations"],
    users: ["Users", "Account management"],
    teams: ["Teams", "Community management"],
    reports: ["Reports", "Trust & safety"],
    warnings: ["Warnings", "Trust & safety"],
    restrictions: ["Restrictions", "Trust & safety"],
    appeals: ["Appeals", "Trust & safety"],
    analytics: ["Analytics", "Intelligence"],
    performance: ["Performance", "Intelligence"],
    audit: ["Activity log", "Intelligence"],
    health: ["System health", "System"],
    settings: ["Settings", "System"]
  };

  const state = {
    section: "overview",
    charts: {},
    users: { page: 1, pageSize: 15 },
    teams: { page: 1, pageSize: 15 },
    reports: { page: 1, pageSize: 15 },
    audit: { page: 1, pageSize: 20 },
    admin: null,
    userAnalytics: null,
    teamAnalytics: null
  };

  const errorBox = $("#admin-error");

  function showError(message) {
    if (!errorBox) return;
    errorBox.textContent = message;
    errorBox.hidden = false;
    window.clearTimeout(showError.timer);
    showError.timer = window.setTimeout(() => { errorBox.hidden = true; }, 8000);
  }

  function clearError() {
    if (errorBox) errorBox.hidden = true;
  }

  function fmtNum(value) {
    if (value === null || value === undefined || value === "") return "—";
    return NF.format(Number(value));
  }

  function fmtHours(value) {
    if (value === null || value === undefined) return "—";
    const n = Number(value);
    return (n >= 100 ? n.toFixed(0) : n.toFixed(1)) + "h";
  }

  function fmtMs(value) {
    if (value === null || value === undefined) return "—";
    return Number(value).toFixed(1) + " ms";
  }

  function fmtPct(value) {
    if (value === null || value === undefined) return "—";
    return Number(value).toFixed(value % 1 === 0 ? 0 : 1) + "%";
  }

  function fmtDate(value) {
    if (!value) return "—";
    const d = new Date(value);
    return Number.isNaN(d.getTime()) ? "—" : d.toLocaleDateString(undefined, { month: "short", day: "numeric", year: "numeric" });
  }

  function fmtDateTime(value) {
    if (!value) return "—";
    const d = new Date(value);
    return Number.isNaN(d.getTime()) ? "—" : d.toLocaleString(undefined, { month: "short", day: "numeric", hour: "numeric", minute: "2-digit" });
  }

  function fmtAgo(value) {
    if (!value) return "—";
    const d = new Date(value);
    if (Number.isNaN(d.getTime())) return "—";
    const sec = Math.round((Date.now() - d.getTime()) / 1000);
    if (sec < 60) return "just now";
    if (sec < 3600) return Math.floor(sec / 60) + "m ago";
    if (sec < 86400) return Math.floor(sec / 3600) + "h ago";
    if (sec < 604800) return Math.floor(sec / 86400) + "d ago";
    return fmtDate(value);
  }

  function fmtBytes(bytes) {
    if (!bytes) return "0 MB";
    return (bytes / (1024 * 1024)).toFixed(1) + " MB";
  }

  function tag(text, tone) {
    const span = UI.el("span", { class: "admin-tag " + (tone || "neutral") }, String(text || "—"));
    return span;
  }

  function statusTone(status) {
    const s = String(status || "").toLowerCase();
    if (s === "active" || s === "approved" || s === "resolved" || s === "available" || s === "healthy") return "success";
    if (s === "pending" || s === "underreview" || s === "under review" || s === "warning" || s === "escalated") return "warn";
    if (s === "banned" || s === "rejected" || s === "suspended" || s === "unavailable" || s === "unhealthy") return "danger";
    if (s === "dismissed" || s === "reversed" || s === "cancelled" || s === "expired") return "neutral";
    return "info";
  }

  function statusLabel(value) {
    const s = String(value || "");
    if (s === "UnderReview") return "Under review";
    return s.replace(/([a-z])([A-Z])/g, "$1 $2");
  }

  function cell(main, sub) {
    const wrap = UI.el("div", { class: "admin-cell-main" });
    wrap.appendChild(UI.el("strong", { text: main == null || main === "" ? "—" : String(main) }));
    if (sub) wrap.appendChild(UI.el("small", { text: sub }));
    const td = UI.el("td");
    td.appendChild(wrap);
    return td;
  }

  function textCell(text, className) {
    const td = UI.el("td", { class: className || "" }, text == null || text === "" ? "—" : String(text));
    return td;
  }

  function emptyRow(body, columns, message) {
    const row = UI.el("tr");
    const td = UI.el("td", { class: "admin-empty-cell", colspan: columns }, message);
    row.appendChild(td);
    body.replaceChildren(row);
  }

  function renderPager(id, data, onPage) {
    const host = $(id);
    if (!host) return;
    UI.clear(host);
    if (!data || !data.total) return;
    host.appendChild(UI.el("span", {
      text: "Page " + data.page + " of " + Math.max(1, data.totalPages) + " · " + fmtNum(data.total) + " total"
    }));
    const actions = UI.el("div", { class: "admin-pager-actions" });
    const prev = UI.el("button", { class: "admin-page-btn", type: "button", text: "Previous" });
    prev.disabled = data.page <= 1;
    prev.addEventListener("click", () => onPage(data.page - 1));
    const next = UI.el("button", { class: "admin-page-btn", type: "button", text: "Next" });
    next.disabled = data.page >= data.totalPages;
    next.addEventListener("click", () => onPage(data.page + 1));
    actions.append(prev, next);
    host.appendChild(actions);
  }

  function query(params) {
    const search = new URLSearchParams();
    Object.entries(params).forEach(([key, value]) => {
      if (value !== null && value !== undefined && String(value).trim() !== "") search.set(key, value);
    });
    const text = search.toString();
    return text ? "?" + text : "";
  }

  function setAdminIdentity(user) {
    const name = user.fullName || user.name || "Administrator";
    $("#admin-name").textContent = name;
    $("#admin-email").textContent = user.email || "—";
    $("#admin-avatar").textContent = name.trim().charAt(0).toUpperCase() || "A";
  }

  function updateNavCount(id, value) {
    const node = $(id);
    if (!node) return;
    node.textContent = value ? fmtNum(value) : "";
  }

  function refreshButton() {
    const button = $("#admin-refresh");
    if (!button) return;
    button.classList.add("spinning");
    window.setTimeout(() => button.classList.remove("spinning"), 800);
  }

  function chartDefaults() {
    if (!window.Chart) return false;
    Chart.defaults.color = "#9292AC";
    Chart.defaults.borderColor = "rgba(255,255,255,.06)";
    Chart.defaults.font.family = 'Inter, "Segoe UI", system-ui, sans-serif';
    Chart.defaults.font.size = 10;
    return true;
  }

  function drawChart(id, type, points, options) {
    if (!chartDefaults()) return;
    const canvas = $(id);
    if (!canvas) return;
    if (state.charts[id]) {
      state.charts[id].destroy();
      delete state.charts[id];
    }
    const labels = (points || []).map((p) => p.label);
    const values = (points || []).map((p) => p.value);
    const color = (options && options.color) || "#8B7CFF";
    const fill = (options && options.fill) || "rgba(108,99,255,.16)";
    const isHorizontal = type === "bar" && options && options.horizontal;

    let dataset;
    if (type === "bar") {
      dataset = {
        label: (options && options.label) || "Value",
        data: values,
        backgroundColor: options && options.colors ? options.colors : fill,
        borderColor: options && options.colors ? options.colors : color,
        borderWidth: 0,
        borderRadius: 5,
        barThickness: isHorizontal ? 14 : undefined,
        maxBarThickness: 34
      };
    } else {
      dataset = {
        label: (options && options.label) || "Value",
        data: values,
        borderColor: color,
        backgroundColor: fill,
        borderWidth: 2,
        pointRadius: 2,
        pointHoverRadius: 4,
        pointBackgroundColor: color,
        tension: 0.36,
        fill: true
      };
    }

    const scales = {
      x: { grid: { display: false }, ticks: { maxRotation: 0, autoSkip: true, maxTicksLimit: 8 } },
      y: { beginAtZero: true, grid: { color: "rgba(255,255,255,.05)" }, ticks: { precision: 0 } }
    };
    if (isHorizontal) {
      scales.x = { beginAtZero: true, grid: { color: "rgba(255,255,255,.05)" }, ticks: { precision: 0 } };
      scales.y = { grid: { display: false } };
    }

    state.charts[id] = new Chart(canvas.getContext("2d"), {
      type: type,
      data: { labels: labels, datasets: [dataset] },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        interaction: { mode: "index", intersect: false },
        plugins: {
          legend: { display: false },
          tooltip: {
            backgroundColor: "#1A1A2C",
            borderColor: "#2B2B44",
            borderWidth: 1,
            titleColor: "#F3F3FA",
            bodyColor: "#C9C9DC",
            padding: 10
          }
        },
        scales: scales
      }
    });
  }

  function setSection(name, updateHash) {
    if (!titles[name]) name = "overview";
    state.section = name;
    $$(".admin-nav-link[data-section]").forEach((button) => {
      button.classList.toggle("active", button.dataset.section === name);
    });
    $$(".admin-section-panel").forEach((panel) => {
      panel.classList.toggle("active", panel.dataset.panel === name);
    });
    const title = titles[name];
    $("#admin-title").textContent = title[0];
    $("#admin-eyebrow").textContent = title[1];
    if (updateHash !== false) {
      history.replaceState(null, "", "#" + name);
    }
    closeSidebar();
    loadSection(name);
  }

  function loadSection(name) {
    clearError();
    refreshButton();
    const loaders = {
      overview: loadOverview,
      users: loadUsers,
      teams: loadTeams,
      reports: loadReports,
      warnings: loadWarnings,
      restrictions: loadRestrictions,
      appeals: loadAppeals,
      analytics: loadAnalytics,
      performance: loadPerformance,
      audit: loadAudit,
      health: loadHealth,
      settings: () => Promise.all([checkHealth(), loadPerformance(true)])
    };
    const work = (loaders[name] || (() => Promise.resolve()))();
    if (work && typeof work.catch === "function") {
      work.catch((error) => {
        if (error && error.status === 401) return;
        showError(error.message || "Could not load this section.");
      });
    }
  }

  function openSidebar() {
    $("#admin-sidebar").classList.add("open");
    $("#admin-backdrop").hidden = false;
  }

  function closeSidebar() {
    $("#admin-sidebar").classList.remove("open");
    $("#admin-backdrop").hidden = true;
  }

  async function checkHealth() {
    const pill = $("#admin-health-pill");
    try {
      const response = await fetch("/health", { headers: { Accept: "application/json" }, credentials: "same-origin" });
      const data = await response.json();
      const healthy = response.ok && data.status === "Healthy";
      pill.className = "admin-health-pill " + (healthy ? "ok" : "bad");
      pill.innerHTML = "<i></i>" + (healthy ? "All systems healthy" : "Degraded");
      return { healthy: healthy, data: data, status: response.status };
    } catch (error) {
      pill.className = "admin-health-pill bad";
      pill.innerHTML = "<i></i>Unreachable";
      return { healthy: false, data: { status: "Unreachable", application: "unknown", database: "unknown", detail: error.message }, status: 0 };
    }
  }

  // -------------------------------------------------------------------------
  // Overview
  // -------------------------------------------------------------------------
  async function loadOverview() {
    const [overview, reports, audit] = await Promise.all([
      Api.get("/admin/overview"),
      Api.get("/admin/moderation/reports" + query({ status: "Pending", pageSize: 5 })),
      Api.get("/admin/audit-logs" + query({ pageSize: 6 }))
    ]);

    $$("#overview-stats [data-stat]").forEach((node) => {
      const value = overview[node.dataset.stat];
      node.textContent = node.dataset.stat === "totalStudyHours" ? fmtHours(value) : fmtNum(value);
    });
    $$("#overview-pulse [data-stat]").forEach((node) => {
      node.textContent = fmtNum(overview[node.dataset.stat]);
    });

    const sub = {
      users: fmtNum(overview.activeUsers) + " active · " + fmtNum(overview.suspendedUsers) + " suspended",
      reports: fmtNum(overview.escalatedReports) + " escalated · " + fmtNum(overview.pendingAppeals) + " appeals",
      tasks: fmtNum(overview.totalTasksCompleted) + " tasks completed",
      teams: fmtNum(overview.activeTeams) + " active · " + fmtNum(overview.lockedTeams) + " locked",
      appeals: fmtNum(overview.pendingAppeals) + " pending appeals"
    };
    Object.entries(sub).forEach(([key, text]) => {
      const node = $('#overview-stats [data-sub="' + key + '"]');
      if (node) node.textContent = text;
    });

    updateNavCount("#nav-user-count", overview.totalUsers);
    updateNavCount("#nav-report-count", overview.pendingReports);
    updateNavCount("#nav-appeal-count", overview.pendingAppeals);

    const list = $("#overview-reports");
    UI.clear(list);
    if (!reports.items.length) {
      list.appendChild(UI.el("div", { class: "admin-empty", text: "The moderation queue is clear." }));
    } else {
      reports.items.forEach((report) => {
        const row = UI.el("div", { class: "admin-list-row" });
        row.style.cursor = "pointer";
        row.appendChild(tag(report.targetType, "info"));
        const main = UI.el("div", { class: "admin-list-main" }, [
          UI.el("strong", { text: report.reason + " · " + report.targetType }),
          UI.el("small", { text: (report.reportedUserName || report.reporterName || "Unknown") + " · " + fmtAgo(report.createdAt) })
        ]);
        row.appendChild(main);
        row.appendChild(tag(statusLabel(report.status), statusTone(report.status)));
        row.addEventListener("click", () => openReport(report.reportId));
        list.appendChild(row);
      });
    }

    renderAuditRows($("#overview-audit"), audit.items, 5);
  }

  function renderAuditRows(body, items, columns) {
    if (!body) return;
    body.replaceChildren();
    if (!items || !items.length) {
      emptyRow(body, columns || 5, "No administrative activity yet.");
      return;
    }
    items.forEach((log) => {
      const row = UI.el("tr");
      row.appendChild(textCell(fmtDateTime(log.createdAt)));
      row.appendChild(textCell(log.adminEmail));
      row.appendChild(textCell(log.action));
      row.appendChild(textCell(log.targetType + (log.targetId ? " #" + log.targetId : "")));
      row.appendChild(textCell(log.details || "—"));
      body.appendChild(row);
    });
  }

  // -------------------------------------------------------------------------
  // Users
  // -------------------------------------------------------------------------
  async function loadUsers(page) {
    if (page) state.users.page = page;
    const data = await Api.get("/admin/users" + query({
      search: $("#user-search").value.trim(),
      role: $("#user-role").value,
      status: $("#user-status").value,
      sort: $("#user-sort").value,
      page: state.users.page,
      pageSize: state.users.pageSize
    }));
    updateNavCount("#nav-user-count", data.total);

    const body = $("#users-body");
    UI.clear(body);
    if (!data.items.length) {
      emptyRow(body, 8, "No users match these filters.");
    } else {
      data.items.forEach((user) => {
        const row = UI.el("tr", { class: "clickable" });
        row.addEventListener("click", () => openUser(user.userId));
        row.appendChild(cell(user.fullName, user.email));
        const role = UI.el("td");
        role.appendChild(tag(user.role, user.role === "Admin" ? "admin" : "neutral"));
        row.appendChild(role);
        const status = UI.el("td");
        status.appendChild(tag(statusLabel(user.accountStatus), statusTone(user.accountStatus)));
        row.appendChild(status);
        row.appendChild(textCell(fmtNum(user.teamCount)));
        row.appendChild(textCell(fmtNum(user.reportCount)));
        row.appendChild(textCell(fmtNum(user.warningCount) + (user.strikeCount ? " (" + user.strikeCount + " strike)" : "")));
        row.appendChild(textCell(fmtDate(user.createdAt)));
        const action = UI.el("td");
        const button = UI.el("button", { class: "admin-btn ghost sm", type: "button", text: "Manage" });
        button.addEventListener("click", (event) => { event.stopPropagation(); openUser(user.userId); });
        action.appendChild(button);
        row.appendChild(action);
        body.appendChild(row);
      });
    }
    renderPager("#users-pager", data, loadUsers);
  }

  async function openUser(userId) {
    const user = await Api.get("/admin/users/" + encodeURIComponent(userId));
    const body = UI.el("div");
    const head = UI.el("div", { class: "admin-detail-head" });
    head.appendChild(UI.el("span", { class: "admin-detail-avatar", text: (user.fullName || "?").charAt(0).toUpperCase() }));
    head.appendChild(UI.el("div", {}, [
      UI.el("strong", { text: user.fullName }),
      UI.el("small", { text: user.email + " · " + user.role })
    ]));
    head.appendChild(tag(statusLabel(user.accountStatus), statusTone(user.accountStatus)));
    body.appendChild(head);

    const grid = UI.el("div", { class: "admin-detail-grid" });
    [
      ["Teams", fmtNum(user.teamCount)],
      ["Messages", fmtNum(user.messageCount)],
      ["Reports", fmtNum(user.reportCount)],
      ["Warnings", fmtNum(user.warningCount)],
      ["Strikes", fmtNum(user.strikeCount)],
      ["Study", fmtHours(user.totalStudyHours)],
      ["Completed tasks", fmtNum(user.completedTasks)],
      ["Pending tasks", fmtNum(user.pendingTasks)],
      ["Active days", fmtNum(user.activeDays)]
    ].forEach(([label, value]) => {
      grid.appendChild(UI.el("div", {}, [UI.el("span", { text: label }), UI.el("strong", { text: value })]));
    });
    body.appendChild(grid);

    const meta = UI.el("div", { class: "admin-detail-list" });
    meta.appendChild(UI.el("div", { class: "admin-detail-item", html: "<strong>Joined</strong> " + fmtDate(user.createdAt) }));
    meta.appendChild(UI.el("div", { class: "admin-detail-item", html: "<strong>Last login</strong> " + fmtAgo(user.lastLoginAt) }));
    meta.appendChild(UI.el("div", { class: "admin-detail-item", html: "<strong>Last active</strong> " + fmtAgo(user.lastActiveAt) }));
    meta.appendChild(UI.el("div", { class: "admin-detail-item", html: "<strong>Email</strong> " + (user.emailVerified ? "Verified" : "Not verified") }));
    body.appendChild(meta);

    if (user.teams && user.teams.length) {
      body.appendChild(detailSection("Teams", user.teams.map((team) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>" + escapeHtml(team.teamName) + "</strong> · " + escapeHtml(team.role) + " <small>" + fmtNum(team.totalCompleted) + " tasks · joined " + fmtDate(team.joinedAt) + "</small>" })
      )));
    }

    if (user.warnings && user.warnings.length) {
      body.appendChild(detailSection("Warnings", user.warnings.map((warning) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>#" + warning.warningNumber + " " + escapeHtml(warning.violationType) + (warning.isStrike ? " · strike" : "") + "</strong> <small>" + escapeHtml(warning.reason) + " · " + fmtDateTime(warning.issuedAt) + "</small>" })
      )));
    }

    if (user.reports && user.reports.length) {
      body.appendChild(detailSection("Related reports", user.reports.map((report) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>#" + report.reportId + " " + escapeHtml(report.reason) + "</strong> <small>" + escapeHtml(statusLabel(report.status)) + " · " + fmtDate(report.createdAt) + "</small>" })
      )));
    }

    if (user.auditHistory && user.auditHistory.length) {
      body.appendChild(detailSection("Audit history", user.auditHistory.map((log) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>" + escapeHtml(log.action) + "</strong> <small>" + fmtDateTime(log.createdAt) + " · " + escapeHtml(log.adminEmail) + "</small>" })
      )));
    }

    const actions = UI.el("div", { class: "admin-action-grid" });
    const isActive = user.isActive;
    actions.appendChild(actionButton(user.role === "Admin" ? "Demote to user" : "Promote to admin", () => changeRole(user, user.role === "Admin" ? "User" : "Admin")));
    if (isActive) {
      actions.appendChild(actionButton("Suspend account", () => suspendUser(user)));
      actions.appendChild(actionButton("Ban account", () => banUser(user)));
      actions.appendChild(actionButton("Delete / anonymize", () => deleteUser(user), "danger"));
    } else {
      actions.appendChild(actionButton("Restore account", () => restoreUser(user)));
    }
    actions.appendChild(actionButton("Open user analytics", () => { controller.close(); $("#analytics-user-id").value = user.userId; setSection("analytics", true); $("#analytics-user-load").click(); }));
    body.appendChild(UI.el("div", { class: "admin-detail-section" }, [UI.el("h3", { text: "Actions" }), actions]));

    const controller = UI.modal({ title: "User · " + user.fullName, size: "lg", body: body });

    function actionButton(label, handler, tone) {
      const button = UI.el("button", { class: "admin-btn " + (tone === "danger" ? "danger" : "ghost") + " sm", type: "button", text: label });
      button.addEventListener("click", () => handler());
      return button;
    }
    controller._actions = actions;
  }

  function detailSection(title, nodes) {
    const section = UI.el("div", { class: "admin-detail-section" });
    section.appendChild(UI.el("h3", { text: title }));
    const list = UI.el("div", { class: "admin-detail-list" });
    nodes.forEach((node) => list.appendChild(node));
    section.appendChild(list);
    return section;
  }

  function escapeHtml(value) {
    return String(value == null ? "" : value)
      .replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;").replace(/'/g, "&#39;");
  }

  async function changeRole(user, role) {
    const confirmed = await UI.confirmDialog({
      title: role === "Admin" ? "Promote to administrator?" : "Remove administrator role?",
      message: user.fullName + " (" + user.email + ") will become " + (role === "Admin" ? "an administrator." : "a regular user."),
      confirmLabel: role === "Admin" ? "Promote" : "Demote",
      danger: false
    });
    if (!confirmed) return;
    try {
      await Api.post("/admin/users/" + encodeURIComponent(user.userId) + "/role", { role: role });
      UI.toast("Role updated.", "success");
      loadUsers();
      loadOverview().catch(() => {});
      $$(".modal-backdrop").forEach((node) => node.remove());
    } catch (error) {
      showError(error.message);
    }
  }

  function suspendUser(user) {
    const form = formNode([
      field("Reason", UI.el("textarea", { name: "reason", placeholder: "Explain the suspension" })),
      field("Days (blank = indefinite)", UI.el("input", { name: "days", type: "number", min: "1", max: "365", placeholder: "7" }))
    ]);
    UI.modal({
      title: "Suspend " + user.fullName,
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Suspend account",
          className: "btn-danger",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            const days = form.querySelector('[name="days"]').value;
            if (reason.length < 3) { UI.toast("Please provide a reason.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/users/" + encodeURIComponent(user.userId) + "/suspend", { reason: reason, days: days ? Number(days) : null });
              UI.toast("Account suspended.", "success");
              close();
              loadUsers();
              loadOverview().catch(() => {});
            } catch (error) {
              UI.toast(error.message, "error");
              button.disabled = false;
            }
            return false;
          }
        }
      ]
    });
  }

  function banUser(user) {
    const form = formNode([
      field("Reason", UI.el("textarea", { name: "reason", placeholder: "Explain the ban. Owned teams will transfer automatically." }))
    ]);
    UI.modal({
      title: "Ban " + user.fullName,
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Ban account",
          className: "btn-danger",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast("Please provide a reason.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/users/" + encodeURIComponent(user.userId) + "/ban", { reason: reason });
              UI.toast("Account banned and team ownership transferred.", "success");
              close();
              loadUsers();
              loadOverview().catch(() => {});
            } catch (error) {
              UI.toast(error.message, "error");
              button.disabled = false;
            }
            return false;
          }
        }
      ]
    });
  }

  function restoreUser(user) {
    const form = formNode([field("Reason", UI.el("textarea", { name: "reason", placeholder: "Why is this account being restored?" }))]);
    UI.modal({
      title: "Restore " + user.fullName,
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Restore account",
          className: "btn-primary",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast("Please provide a reason.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/users/" + encodeURIComponent(user.userId) + "/restore", { reason: reason });
              UI.toast("Account restored.", "success");
              close();
              loadUsers();
              loadOverview().catch(() => {});
            } catch (error) {
              UI.toast(error.message, "error");
              button.disabled = false;
            }
            return false;
          }
        }
      ]
    });
  }

  function deleteUser(user) {
    const form = formNode([field("Reason", UI.el("textarea", { name: "reason", placeholder: "Required for the audit trail" }))]);
    form.appendChild(UI.el("p", { class: "admin-note", text: "Deletion anonymizes the account and preserves moderation evidence, reports and audit history." }));
    UI.modal({
      title: "Delete " + user.fullName,
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Delete account",
          className: "btn-danger",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast("Please provide a reason.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.del("/admin/users/" + encodeURIComponent(user.userId) + "?reason=" + encodeURIComponent(reason));
              UI.toast("Account anonymized.", "success");
              close();
              loadUsers();
              loadOverview().catch(() => {});
            } catch (error) {
              UI.toast(error.message, "error");
              button.disabled = false;
            }
            return false;
          }
        }
      ]
    });
  }

  function openCreateUser() {
    const form = formNode([
      field("Full name", UI.el("input", { name: "fullName", type: "text", placeholder: "Jane Doe" })),
      field("Email", UI.el("input", { name: "email", type: "email", placeholder: "jane@example.com" })),
      field("Temporary password", UI.el("input", { name: "password", type: "password", placeholder: "At least 8 characters" })),
      field("Role", UI.el("select", { name: "role" }, [UI.el("option", { value: "User", text: "User" }), UI.el("option", { value: "Admin", text: "Admin" })]))
    ]);
    UI.modal({
      title: "Create account",
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Create",
          className: "btn-primary",
          onClick: async ({ close, button }) => {
            const payload = {
              fullName: form.querySelector('[name="fullName"]').value.trim(),
              email: form.querySelector('[name="email"]').value.trim(),
              password: form.querySelector('[name="password"]').value,
              role: form.querySelector('[name="role"]').value
            };
            if (!payload.fullName || !payload.email || payload.password.length < 8) { UI.toast("Complete all fields; password needs 8+ characters.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/users", payload);
              UI.toast("Account created.", "success");
              close();
              loadUsers();
              loadOverview().catch(() => {});
            } catch (error) {
              UI.toast(error.message, "error");
              button.disabled = false;
            }
            return false;
          }
        }
      ]
    });
  }

  // -------------------------------------------------------------------------
  // Teams
  // -------------------------------------------------------------------------
  async function loadTeams(page) {
    if (page) state.teams.page = page;
    const data = await Api.get("/admin/teams" + query({
      search: $("#team-search").value.trim(),
      status: $("#team-status").value,
      page: state.teams.page,
      pageSize: state.teams.pageSize
    }));
    const body = $("#teams-body");
    UI.clear(body);
    if (!data.items.length) {
      emptyRow(body, 8, "No teams match these filters.");
    } else {
      data.items.forEach((team) => {
        const row = UI.el("tr", { class: "clickable" });
        row.addEventListener("click", () => openTeam(team.teamId));
        row.appendChild(cell(team.teamName, "#" + team.teamId));
        row.appendChild(cell(team.ownerName, team.ownerEmail));
        row.appendChild(textCell(fmtNum(team.memberCount)));
        row.appendChild(textCell(fmtHours(team.studyHours)));
        row.appendChild(textCell(fmtNum(team.totalMessages)));
        row.appendChild(textCell(fmtNum(team.reportCount)));
        const status = UI.el("td");
        status.appendChild(tag(statusLabel(team.status), statusTone(team.status)));
        row.appendChild(status);
        row.appendChild(textCell(fmtDate(team.createdAt)));
        body.appendChild(row);
      });
    }
    renderPager("#teams-pager", data, loadTeams);
  }

  async function openTeam(teamId) {
    const team = await Api.get("/admin/teams/" + teamId);
    const body = UI.el("div");
    const head = UI.el("div", { class: "admin-detail-head" });
    head.appendChild(UI.el("span", { class: "admin-detail-avatar", text: (team.teamName || "?").charAt(0).toUpperCase() }));
    head.appendChild(UI.el("div", {}, [UI.el("strong", { text: team.teamName }), UI.el("small", { text: team.studyMode + " · " + team.accessMode + " · owner " + team.ownerName })]));
    head.appendChild(tag(team.isLocked ? "Locked" : team.isOwnerless ? "Ownerless" : "Active", team.isLocked ? "danger" : team.isOwnerless ? "warn" : "success"));
    body.appendChild(head);

    const grid = UI.el("div", { class: "admin-detail-grid" });
    [
      ["Members", fmtNum(team.memberCount)],
      ["Messages", fmtNum(team.totalMessages)],
      ["Study", fmtHours(team.studyHours)],
      ["Tasks done", fmtNum(team.completedTeamTasks) + " / " + fmtNum(team.totalTeamTasks)],
      ["Reports", fmtNum(team.reportCount)],
      ["Created", fmtDate(team.createdAt)]
    ].forEach(([label, value]) => grid.appendChild(UI.el("div", {}, [UI.el("span", { text: label }), UI.el("strong", { text: value })])));
    body.appendChild(grid);

    if (team.lockReason) {
      body.appendChild(UI.el("p", { class: "admin-note", text: "Lock reason: " + team.lockReason }));
    }

    if (team.members && team.members.length) {
      body.appendChild(detailSection("Members", team.members.map((member) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>" + escapeHtml(member.fullName) + "</strong> · " + escapeHtml(member.role) + " <small>" + escapeHtml(member.email) + " · " + fmtNum(member.totalCompleted) + " tasks · " + escapeHtml(statusLabel(member.accountStatus)) + "</small>" })
      )));
    }

    if (team.reports && team.reports.length) {
      body.appendChild(detailSection("Reports", team.reports.map((report) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>#" + report.reportId + " " + escapeHtml(report.reason) + "</strong> <small>" + escapeHtml(statusLabel(report.status)) + " · " + fmtDate(report.createdAt) + "</small>" })
      )));
    }

    const actions = UI.el("div", { class: "admin-action-grid" });
    if (team.isLocked) actions.appendChild(teamAction("Unlock team", () => lockTeam(team, false)));
    else actions.appendChild(teamAction("Lock team", () => lockTeam(team, true)));
    actions.appendChild(teamAction("Transfer ownership", () => transferTeam(team)));
    actions.appendChild(teamAction("Delete team", () => deleteTeam(team), "danger"));
    body.appendChild(UI.el("div", { class: "admin-detail-section" }, [UI.el("h3", { text: "Actions" }), actions]));

    UI.modal({ title: "Team · " + team.teamName, size: "lg", body: body });

    function teamAction(label, handler, tone) {
      const button = UI.el("button", { class: "admin-btn " + (tone === "danger" ? "danger" : "ghost") + " sm", type: "button", text: label });
      button.addEventListener("click", handler);
      return button;
    }
  }

  function lockTeam(team, lock) {
    const form = formNode([field("Reason", UI.el("textarea", { name: "reason", placeholder: lock ? "Why is this team being locked?" : "Why is this team being unlocked?" }))]);
    UI.modal({
      title: (lock ? "Lock " : "Unlock ") + team.teamName,
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: lock ? "Lock team" : "Unlock team",
          className: lock ? "btn-danger" : "btn-primary",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast("Please provide a reason.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/teams/" + team.teamId + "/" + (lock ? "lock" : "unlock"), { reason: reason });
              UI.toast(lock ? "Team locked." : "Team unlocked.", "success");
              close();
              loadTeams();
              loadOverview().catch(() => {});
            } catch (error) {
              UI.toast(error.message, "error");
              button.disabled = false;
            }
            return false;
          }
        }
      ]
    });
  }

  function transferTeam(team) {
    const options = (team.members || []).map((member) => UI.el("option", { value: member.userId, text: member.fullName + " · " + member.email }));
    const form = formNode([
      field("New owner", UI.el("select", { name: "owner" }, options)),
      field("Reason", UI.el("textarea", { name: "reason", placeholder: "Explain the ownership transfer" }))
    ]);
    if (!options.length) {
      UI.toast("This team has no members to transfer ownership to.", "error");
      return;
    }
    UI.modal({
      title: "Transfer " + team.teamName,
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Transfer",
          className: "btn-primary",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast("Please provide a reason.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/teams/" + team.teamId + "/transfer-ownership", { newOwnerUserId: form.querySelector('[name="owner"]').value, reason: reason });
              UI.toast("Ownership transferred.", "success");
              close();
              loadTeams();
            } catch (error) {
              UI.toast(error.message, "error");
              button.disabled = false;
            }
            return false;
          }
        }
      ]
    });
  }

  function deleteTeam(team) {
    const form = formNode([field("Reason", UI.el("textarea", { name: "reason", placeholder: "Required for the audit trail" }))]);
    form.appendChild(UI.el("p", { class: "admin-note", text: "Team messages and tasks will be removed. Reports keep their history but lose the team reference." }));
    UI.modal({
      title: "Delete " + team.teamName,
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Delete team",
          className: "btn-danger",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast("Please provide a reason.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.del("/admin/teams/" + team.teamId + "?reason=" + encodeURIComponent(reason));
              UI.toast("Team deleted.", "success");
              close();
              loadTeams();
              loadOverview().catch(() => {});
            } catch (error) {
              UI.toast(error.message, "error");
              button.disabled = false;
            }
            return false;
          }
        }
      ]
    });
  }

  // -------------------------------------------------------------------------
  // Reports
  // -------------------------------------------------------------------------
  async function loadReports(page) {
    if (page) state.reports.page = page;
    const data = await Api.get("/admin/moderation/reports" + query({
      search: $("#report-search").value.trim(),
      status: $("#report-status").value,
      reason: $("#report-reason").value,
      targetType: $("#report-target").value,
      page: state.reports.page,
      pageSize: state.reports.pageSize
    }));
    const body = $("#reports-body");
    UI.clear(body);
    if (!data.items.length) {
      emptyRow(body, 8, "No reports match these filters.");
    } else {
      data.items.forEach((report) => {
        const row = UI.el("tr", { class: "clickable" });
        row.addEventListener("click", () => openReport(report.reportId));
        row.appendChild(textCell("#" + report.reportId));
        row.appendChild(textCell(statusLabel(report.targetType)));
        row.appendChild(textCell(statusLabel(report.reason)));
        row.appendChild(textCell(report.reporterName));
        row.appendChild(textCell(report.reportedUserName || "—"));
        row.appendChild(textCell(report.teamName || "—"));
        const status = UI.el("td");
        status.appendChild(tag(statusLabel(report.status), statusTone(report.status)));
        row.appendChild(status);
        row.appendChild(textCell(fmtDate(report.createdAt)));
        body.appendChild(row);
      });
    }
    renderPager("#reports-pager", data, loadReports);
  }

  async function openReport(reportId) {
    const detail = await Api.get("/admin/moderation/reports/" + reportId);
    const report = detail.report;
    const body = UI.el("div");
    const head = UI.el("div", { class: "admin-detail-head" });
    head.appendChild(UI.el("span", { class: "admin-detail-avatar", text: "!" }));
    head.appendChild(UI.el("div", {}, [UI.el("strong", { text: "Report #" + report.reportId + " · " + statusLabel(report.reason) }), UI.el("small", { text: statusLabel(report.targetType) + " · " + report.reporterName + " · " + fmtDateTime(report.createdAt) })]));
    head.appendChild(tag(statusLabel(report.status), statusTone(report.status)));
    body.appendChild(head);

    const grid = UI.el("div", { class: "admin-detail-grid" });
    [
      ["Reported user", report.reportedUserName || "—"],
      ["Reported status", detail.reportedUserStatus || "—"],
      ["Team", report.teamName || "—"],
      ["Message", report.messageId ? "#" + report.messageId : "—"],
      ["Reviewed", report.reviewedAt ? fmtDateTime(report.reviewedAt) : "—"],
      ["Decision", report.adminDecision || "—"]
    ].forEach(([label, value]) => grid.appendChild(UI.el("div", {}, [UI.el("span", { text: label }), UI.el("strong", { text: value })])));
    body.appendChild(grid);

    if (detail.reportedMessage) {
      body.appendChild(UI.el("div", { class: "admin-detail-section" }, [
        UI.el("h3", { text: "Reported message" }),
        UI.el("div", { class: "admin-message reported" }, [
          UI.el("strong", { text: report.reportedUserName || "Unknown" }),
          UI.el("p", { text: detail.reportedMessage })
        ])
      ]));
    }

    if (detail.context && detail.context.length) {
      const context = UI.el("div", { class: "admin-message-context" });
      detail.context.forEach((message) => {
        const node = UI.el("div", { class: "admin-message" + (message.isReported ? " reported" : "") });
        node.appendChild(UI.el("strong", { text: message.senderName }));
        node.appendChild(UI.el("time", { text: fmtDateTime(message.sentAt) }));
        node.appendChild(UI.el("p", { text: message.content }));
        context.appendChild(node);
      });
      body.appendChild(UI.el("div", { class: "admin-detail-section" }, [UI.el("h3", { text: "Message context" }), context]));
    }

    if (detail.reportedUserWarnings && detail.reportedUserWarnings.length) {
      body.appendChild(detailSection("Reported user's warnings", detail.reportedUserWarnings.map((warning) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>#" + warning.warningNumber + " " + escapeHtml(warning.violationType) + (warning.isStrike ? " · strike" : "") + "</strong> <small>" + escapeHtml(warning.reason) + " · " + escapeHtml(warning.status) + " · " + fmtDate(warning.issuedAt) + "</small>" })
      )));
    }

    if (detail.relatedReports && detail.relatedReports.length) {
      body.appendChild(detailSection("Related reports", detail.relatedReports.map((related) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>#" + related.reportId + " " + escapeHtml(related.reason) + "</strong> <small>" + escapeHtml(statusLabel(related.status)) + " · " + fmtDate(related.createdAt) + "</small>" })
      )));
    }

    if (detail.note) {
      body.appendChild(UI.el("p", { class: "admin-note", text: detail.note }));
    }

    const actions = UI.el("div", { class: "admin-action-grid" });
    const buttons = [
      ["Mark under review", "underreview", "ghost"],
      ["Resolve", "resolve", "primary"],
      ["Dismiss", "dismiss", "ghost"],
      ["Escalate", "escalate", "danger"],
      ["Issue warning", "warn", "ghost"],
      ["Issue strike", "strike", "danger"],
      ["Suspend reported user", "suspend", "danger"],
      ["Ban reported user", "ban", "danger"]
    ];
    if (report.messageId) buttons.push(["Delete reported message", "deletemessage", "danger"]);
    if (report.teamId) {
      buttons.push(["Lock team", "lockteam", "ghost"]);
      buttons.push(["Delete team", "deleteteam", "danger"]);
    }
    buttons.forEach(([label, action, tone]) => {
      const button = UI.el("button", { class: "admin-btn " + tone + " sm", type: "button", text: label });
      button.addEventListener("click", () => moderationAction(report.reportId, action));
      actions.appendChild(button);
    });
    body.appendChild(UI.el("div", { class: "admin-detail-section" }, [UI.el("h3", { text: "Moderation actions" }), actions]));

    UI.modal({ title: "Report #" + report.reportId, size: "lg", body: body });
  }

  function moderationAction(reportId, action) {
    const needsViolation = action === "warn" || action === "strike";
    const form = formNode([
      field("Reason", UI.el("textarea", { name: "reason", placeholder: "Recorded in the audit log" }))
    ]);
    let violation = null;
    if (needsViolation) {
      violation = UI.el("select", { name: "violationType" }, [
        "Harassment", "Spam", "HateSpeech", "InappropriateContent", "Impersonation", "Cheating", "Other"
      ].map((value) => UI.el("option", { value: value, text: statusLabel(value) })));
      form.insertBefore(field("Violation type", violation), form.firstChild);
    }
    UI.modal({
      title: "Confirm: " + action,
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Apply action",
          className: action === "dismiss" || action === "underreview" ? "btn-primary" : "btn-danger",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast("Please provide a reason.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/moderation/reports/" + reportId + "/action", {
                action: action,
                reason: reason,
                violationType: violation ? violation.value : null,
                isStrike: action === "strike"
              });
              UI.toast("Moderation action applied.", "success");
              close();
              loadReports();
              loadOverview().catch(() => {});
            } catch (error) {
              UI.toast(error.message, "error");
              button.disabled = false;
            }
            return false;
          }
        }
      ]
    });
  }

  // -------------------------------------------------------------------------
  // Warnings / restrictions / appeals
  // -------------------------------------------------------------------------
  async function loadWarnings() {
    const items = await Api.get("/admin/moderation/warnings" + query({ search: $("#warning-search").value.trim() }));
    const body = $("#warnings-body");
    UI.clear(body);
    if (!items.length) { emptyRow(body, 9, "No warnings found."); return; }
    items.forEach((warning) => {
      const row = UI.el("tr");
      row.appendChild(textCell("#" + warning.warningNumber));
      row.appendChild(cell(warning.userName, warning.userEmail));
      row.appendChild(textCell(statusLabel(warning.violationType)));
      const type = UI.el("td");
      type.appendChild(tag(warning.isStrike ? "Strike" : "Warning", warning.isStrike ? "danger" : "warn"));
      row.appendChild(type);
      row.appendChild(textCell(warning.reason));
      row.appendChild(textCell(warning.issuedBy));
      row.appendChild(textCell(fmtDateTime(warning.issuedAt)));
      const status = UI.el("td");
      status.appendChild(tag(statusLabel(warning.status), statusTone(warning.status)));
      row.appendChild(status);
      const action = UI.el("td");
      if (warning.status === "Active") {
        const button = UI.el("button", { class: "admin-btn ghost sm", type: "button", text: "Cancel" });
        button.addEventListener("click", () => cancelWarning(warning));
        action.appendChild(button);
      }
      row.appendChild(action);
      body.appendChild(row);
    });
  }

  function cancelWarning(warning) {
    const form = formNode([field("Reason", UI.el("textarea", { name: "reason", placeholder: "Why is this warning being cancelled?" }))]);
    UI.modal({
      title: "Cancel warning #" + warning.warningNumber,
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Cancel warning",
          className: "btn-danger",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast("Please provide a reason.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/moderation/warnings/" + warning.userWarningId + "/cancel", { reason: reason });
              UI.toast("Warning cancelled.", "success");
              close();
              loadWarnings();
            } catch (error) {
              UI.toast(error.message, "error");
              button.disabled = false;
            }
            return false;
          }
        }
      ]
    });
  }

  async function loadRestrictions() {
    const items = await Api.get("/admin/moderation/restrictions" + query({ search: $("#restriction-search").value.trim() }));
    const body = $("#restrictions-body");
    UI.clear(body);
    if (!items.length) { emptyRow(body, 8, "No restrictions found."); return; }
    items.forEach((restriction) => {
      const row = UI.el("tr");
      row.appendChild(cell(restriction.userName, restriction.userEmail));
      const type = UI.el("td");
      type.appendChild(tag(statusLabel(restriction.type), restriction.type === "Ban" ? "danger" : "warn"));
      row.appendChild(type);
      row.appendChild(textCell(restriction.reason));
      row.appendChild(textCell(restriction.reportReference || "—"));
      row.appendChild(textCell(restriction.issuedBy));
      row.appendChild(textCell(fmtDateTime(restriction.issuedAt)));
      row.appendChild(textCell(restriction.expiresAt ? fmtDateTime(restriction.expiresAt) : "Indefinite"));
      const stateCell = UI.el("td");
      stateCell.appendChild(tag(restriction.isActive ? "Active" : "Expired", restriction.isActive ? "success" : "neutral"));
      row.appendChild(stateCell);
      body.appendChild(row);
    });
  }

  async function loadAppeals() {
    const items = await Api.get("/admin/moderation/appeals" + query({ status: $("#appeal-status").value }));
    const body = $("#appeals-body");
    UI.clear(body);
    if (!items.length) { emptyRow(body, 7, "No appeals found."); return; }
    items.forEach((appeal) => {
      const row = UI.el("tr");
      row.appendChild(cell(appeal.userName, appeal.userEmail));
      row.appendChild(textCell(appeal.target));
      row.appendChild(textCell(appeal.reason));
      const status = UI.el("td");
      status.appendChild(tag(statusLabel(appeal.status), statusTone(appeal.status)));
      row.appendChild(status);
      row.appendChild(textCell(fmtDateTime(appeal.createdAt)));
      row.appendChild(textCell(appeal.reviewedBy || "—"));
      const action = UI.el("td");
      if (appeal.status === "Pending") {
        const button = UI.el("button", { class: "admin-btn ghost sm", type: "button", text: "Decide" });
        button.addEventListener("click", () => decideAppeal(appeal));
        action.appendChild(button);
      }
      row.appendChild(action);
      body.appendChild(row);
    });
    updateNavCount("#nav-appeal-count", items.filter((appeal) => appeal.status === "Pending").length);
  }

  function decideAppeal(appeal) {
    const form = formNode([
      field("Decision", UI.el("select", { name: "decision" }, [
        UI.el("option", { value: "Approved", text: "Approve · reverse the penalty" }),
        UI.el("option", { value: "Rejected", text: "Reject · keep the penalty" })
      ])),
      field("Reason", UI.el("textarea", { name: "reason", placeholder: "Explain the decision" }))
    ]);
    UI.modal({
      title: "Appeal from " + appeal.userName,
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Submit decision",
          className: "btn-primary",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast("Please provide a reason.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/moderation/appeals/" + appeal.moderationAppealId + "/decision", {
                decision: form.querySelector('[name="decision"]').value,
                reason: reason
              });
              UI.toast("Appeal decided.", "success");
              close();
              loadAppeals();
            } catch (error) {
              UI.toast(error.message, "error");
              button.disabled = false;
            }
            return false;
          }
        }
      ]
    });
  }

  // -------------------------------------------------------------------------
  // Analytics
  // -------------------------------------------------------------------------
  async function loadAnalytics() {
    const from = $("#analytics-from").value;
    const to = $("#analytics-to").value;
    const [data, audience] = await Promise.all([
      Api.get("/admin/analytics/global" + query({ from: from, to: to })),
      Api.get("/admin/analytics/audience" + query({ from: from, to: to }))
    ]);
    $("#an-active").textContent = fmtNum(data.activeUsers7d);
    $("#an-new").textContent = fmtNum(data.newRegistrations30d);
    $("#an-sessions").textContent = fmtNum(data.totalSessions);
    $("#an-messages").textContent = fmtNum(data.totalMessages);
    drawChart("#chart-registrations", "line", data.registrationsTrend, { color: "#8B7CFF", label: "Registrations" });
    drawChart("#chart-activity", "line", data.activityTrend, { color: "#F7B955", fill: "rgba(247,185,85,.14)", label: "Activity" });
    drawChart("#chart-features", "bar", data.featureUsage.map((item) => ({ label: item.feature, value: item.count })), {
      horizontal: true, color: "#6C63FF", fill: "rgba(108,99,255,.55)", label: "Usage"
    });
    drawChart("#chart-countries", "bar", audience.countries.map((item) => ({ label: item.country, value: item.visitors })), {
      horizontal: true, color: "#4ADE9A", fill: "rgba(74,222,154,.55)", label: "Visitors"
    });
    drawChart("#chart-devices", "bar", audience.deviceDistribution, {
      horizontal: true, color: "#F7B955", fill: "rgba(247,185,85,.55)", label: "Visits"
    });
    drawChart("#chart-browsers", "bar", audience.browserDistribution, {
      horizontal: true, color: "#8B7CFF", fill: "rgba(139,124,255,.55)", label: "Visits"
    });
    const visitBody = $("#analytics-recent-visits");
    if (visitBody) {
      UI.clear(visitBody);
      if (!audience.recentVisits.length) {
        visitBody.appendChild(UI.el("tr", {}, UI.el("td", { class: "admin-empty-cell", colspan: "4", text: "No page visits recorded yet." })));
      } else {
        audience.recentVisits.slice(0, 8).forEach((visit) => {
          visitBody.appendChild(UI.el("tr", {}, [
            UI.el("td", {}, UI.el("strong", { text: visit.country + (visit.countryCode && visit.countryCode !== "??" ? " · " + visit.countryCode : "") })),
            UI.el("td", { text: visit.city || "—" }),
            UI.el("td", { text: visit.path }),
            UI.el("td", { text: fmtDateTime(visit.visitedAt) })
          ]));
        });
      }
    }
    $("#analytics-note").textContent = data.geographicNote || audience.note || "No additional audience data is available.";
    if (state.userAnalytics) renderUserAnalytics(state.userAnalytics);
    if (state.teamAnalytics) renderTeamAnalytics(state.teamAnalytics);
  }

  async function loadUserAnalytics() {
    const id = $("#analytics-user-id").value.trim();
    if (!id) { UI.toast("Enter a user ID.", "error"); return; }
    const from = $("#analytics-from").value;
    const to = $("#analytics-to").value;
    state.userAnalytics = await Api.get("/admin/analytics/users/" + encodeURIComponent(id) + query({ from: from, to: to }));
    renderUserAnalytics(state.userAnalytics);
  }

  function renderUserAnalytics(data) {
    const panel = $("#user-analytics-panel");
    panel.hidden = false;
    UI.clear(panel);
    panel.appendChild(UI.el("h4", { text: "User · " + data.fullName }));
    const grid = UI.el("div", { class: "admin-mini-grid" });
    [
      ["Study", fmtHours(data.totalStudyHours)],
      ["Daily", data.dailyStudyMinutes + "m"],
      ["Weekly", data.weeklyStudyMinutes + "m"],
      ["Monthly", data.monthlyStudyMinutes + "m"],
      ["Completion", fmtPct(data.completionRate)],
      ["Teams", fmtNum(data.teamsJoined)]
    ].forEach(([label, value]) => grid.appendChild(UI.el("div", {}, [UI.el("span", { text: label }), UI.el("strong", { text: value })])));
    panel.appendChild(grid);
    const canvas = UI.el("canvas", { id: "chart-user-study" });
    const box = UI.el("div", { class: "admin-chart" }, canvas);
    panel.appendChild(box);
    drawChart("#chart-user-study", "line", data.studyTrend, { color: "#4ADE9A", fill: "rgba(74,222,154,.13)", label: "Study minutes" });
  }

  async function loadTeamAnalytics() {
    const id = $("#analytics-team-id").value.trim();
    if (!id) { UI.toast("Enter a team ID.", "error"); return; }
    const from = $("#analytics-from").value;
    const to = $("#analytics-to").value;
    state.teamAnalytics = await Api.get("/admin/analytics/teams/" + encodeURIComponent(id) + query({ from: from, to: to }));
    renderTeamAnalytics(state.teamAnalytics);
  }

  function renderTeamAnalytics(data) {
    const panel = $("#team-analytics-panel");
    panel.hidden = false;
    UI.clear(panel);
    panel.appendChild(UI.el("h4", { text: "Team · " + data.teamName }));
    const grid = UI.el("div", { class: "admin-mini-grid" });
    [
      ["Study", fmtHours(data.totalStudyHours)],
      ["Members", fmtNum(data.activeMembers) + " / " + fmtNum(data.totalMembers)],
      ["Tasks", fmtNum(data.completedTeamTasks)],
      ["Completion", fmtPct(data.taskCompletionRate)],
      ["Messages", fmtNum(data.messagesSent)],
      ["Growth · 7d", fmtNum(data.growthPerWeek)]
    ].forEach(([label, value]) => grid.appendChild(UI.el("div", {}, [UI.el("span", { text: label }), UI.el("strong", { text: value })])));
    panel.appendChild(grid);
    const canvas = UI.el("canvas", { id: "chart-team-activity" });
    const box = UI.el("div", { class: "admin-chart" }, canvas);
    panel.appendChild(box);
    drawChart("#chart-team-activity", "line", data.activityTrend, { color: "#F7B955", fill: "rgba(247,185,85,.14)", label: "Activity" });
  }

  // -------------------------------------------------------------------------
  // Performance
  // -------------------------------------------------------------------------
  async function loadPerformance(silent) {
    const data = await Api.get("/admin/performance");
    if (!silent) {
      $("#perf-uptime").textContent = data.uptimeHours.toFixed(2) + "h";
      $("#perf-started").textContent = "Since " + fmtDateTime(data.startedAt);
      $("#perf-rpm").textContent = data.requestsPerMinute.toFixed(2);
      $("#perf-total").textContent = fmtNum(data.totalRequests) + " requests";
      $("#perf-p50").textContent = fmtMs(data.p50Ms);
      $("#perf-p95").textContent = fmtMs(data.p95Ms);
      $("#perf-p99").textContent = fmtMs(data.p99Ms);
      $("#perf-errors").textContent = fmtPct(data.errorRate);
      $("#perf-memory").textContent = fmtBytes(data.processMemoryBytes);
      $("#perf-threads").textContent = fmtNum(data.threadCount);
      $("#perf-total-2").textContent = fmtNum(data.totalRequests);
      $("#perf-samples").textContent = fmtNum(data.totalRequests);
      const health = $("#perf-health");
      health.className = "admin-status-dot " + (data.healthHealthy ? "ok" : "bad");
      health.innerHTML = "<i></i>" + (data.healthHealthy ? "Healthy" : "Degraded");
      $("#perf-health-text").textContent = data.healthStatus;
      drawChart("#chart-requests", "line", data.requestsTrend, { color: "#5CC8FF", fill: "rgba(92,200,255,.12)", label: "Requests" });
      renderEndpointRows($("#perf-slow"), data.slowestEndpoints);
      renderEndpointRows($("#perf-hot"), data.mostCalledEndpoints);
      renderMetrics($("#perf-db"), data.databaseMetrics);
      renderMetrics($("#perf-infra"), data.infrastructureMetrics);
    }
    return data;
  }

  function renderEndpointRows(body, items) {
    if (!body) return;
    body.replaceChildren();
    if (!items || !items.length) { emptyRow(body, 6, "No request samples yet. Browse the console to generate traffic."); return; }
    items.forEach((item) => {
      const row = UI.el("tr");
      row.appendChild(textCell(item.endpoint));
      row.appendChild(textCell(item.method));
      row.appendChild(textCell(fmtNum(item.requests)));
      row.appendChild(textCell(fmtMs(item.averageMs)));
      row.appendChild(textCell(fmtMs(item.p95Ms)));
      row.appendChild(textCell(fmtPct(item.errorRate)));
      body.appendChild(row);
    });
  }

  function renderMetrics(host, items) {
    if (!host) return;
    UI.clear(host);
    (items || []).forEach((metric) => {
      const row = UI.el("div", { class: "admin-metric-row" });
      row.appendChild(UI.el("div", {}, [UI.el("strong", { text: metric.metric }), UI.el("small", { text: metric.detail })]));
      row.appendChild(tag(metric.status, statusTone(metric.status)));
      host.appendChild(row);
    });
  }

  // -------------------------------------------------------------------------
  // Audit
  // -------------------------------------------------------------------------
  async function loadAudit(page) {
    if (page) state.audit.page = page;
    const data = await Api.get("/admin/audit-logs" + query({
      search: $("#audit-search").value.trim(),
      action: $("#audit-action").value.trim(),
      page: state.audit.page,
      pageSize: state.audit.pageSize
    }));
    renderAuditRows($("#audit-body"), data.items, 5);
    renderPager("#audit-pager", data, loadAudit);
  }

  // -------------------------------------------------------------------------
  // Health
  // -------------------------------------------------------------------------
  async function loadHealth() {
    const [health, performance] = await Promise.all([checkHealth(), Api.get("/admin/performance")]);
    const hero = $("#health-hero");
    hero.className = "admin-health-hero " + (health.healthy ? "ok" : "bad");
    UI.clear(hero);
    hero.appendChild(UI.el("span", { class: "admin-health-orb" }));
    hero.appendChild(UI.el("div", {}, [
      UI.el("strong", { text: health.healthy ? "Operational" : "Degraded" }),
      UI.el("p", { text: health.data.database === "reachable" ? "Application and database are responding." : "One or more dependencies are unavailable." })
    ]));

    const details = $("#health-details");
    UI.clear(details);
    [
      ["Status", health.data.status || "Unknown"],
      ["Application", health.data.application || "unknown"],
      ["Database", health.data.database || "unknown"],
      ["Checked", fmtDateTime(health.data.checkedAtUtc) || "just now"],
      ["Detail", health.data.detail || "No issues reported."]
    ].forEach(([label, value]) => details.appendChild(UI.el("div", {}, [UI.el("span", { text: label }), UI.el("strong", { text: value })])));

    const services = $("#health-services");
    const serviceRows = [
      ["Admin API", "Operational", "Authenticated"],
      ["Request metrics", "Operational", "In-process"],
      ["Audit trail", "Operational", "Persistent"],
      ["Moderation engine", "Operational", "Automated escalation"],
      ["CDN charts", "Optional", "jsDelivr"],
      ["Geolocation", "Operational", "ipwho.is + cache"]
    ];
    UI.clear(services);
    serviceRows.forEach(([name, status, detail]) => {
      const row = UI.el("div", { class: "admin-service" });
      const dot = UI.el("span", { class: "dot" });
      if (status !== "Operational") dot.style.background = status === "Unavailable" ? "#FF6B6B" : "#F7B955";
      row.appendChild(dot);
      row.appendChild(UI.el("strong", { text: name }));
      row.appendChild(tag(status, statusTone(status)));
      row.appendChild(UI.el("small", { text: detail }));
      services.appendChild(row);
    });

    renderMetrics($("#health-performance"), performance.databaseMetrics.concat(performance.infrastructureMetrics));
  }

  // -------------------------------------------------------------------------
  // Form helpers
  // -------------------------------------------------------------------------
  function field(label, input) {
    const wrap = UI.el("label");
    wrap.appendChild(UI.el("span", { text: label }));
    wrap.appendChild(input);
    return wrap;
  }

  function formNode(children) {
    const form = UI.el("div", { class: "admin-form" });
    children.forEach((child) => form.appendChild(child));
    return form;
  }

  // -------------------------------------------------------------------------
  // Wiring
  // -------------------------------------------------------------------------
  function wire() {
    $$(".admin-nav-link[data-section]").forEach((button) => {
      button.addEventListener("click", () => setSection(button.dataset.section, true));
    });
    $$("[data-goto]").forEach((button) => {
      button.addEventListener("click", () => setSection(button.dataset.goto, true));
    });
    $("#admin-menu-btn").addEventListener("click", openSidebar);
    $("#admin-sidebar-close").addEventListener("click", closeSidebar);
    $("#admin-backdrop").addEventListener("click", closeSidebar);
    $("#admin-refresh").addEventListener("click", () => loadSection(state.section));
    $("#health-check").addEventListener("click", () => loadHealth().catch((error) => showError(error.message)));

    let timer;
    $("#user-search").addEventListener("input", () => {
      window.clearTimeout(timer);
      timer = window.setTimeout(() => loadUsers(1).catch((error) => showError(error.message)), 280);
    });
    ["#user-role", "#user-status", "#user-sort"].forEach((selector) => {
      $(selector).addEventListener("change", () => loadUsers(1).catch((error) => showError(error.message)));
    });
    $("#user-create").addEventListener("click", openCreateUser);

    $("#team-search").addEventListener("input", () => {
      window.clearTimeout(timer);
      timer = window.setTimeout(() => loadTeams(1).catch((error) => showError(error.message)), 280);
    });
    $("#team-status").addEventListener("change", () => loadTeams(1).catch((error) => showError(error.message)));

    $("#report-search").addEventListener("input", () => {
      window.clearTimeout(timer);
      timer = window.setTimeout(() => loadReports(1).catch((error) => showError(error.message)), 280);
    });
    ["#report-status", "#report-reason", "#report-target"].forEach((selector) => {
      $(selector).addEventListener("change", () => loadReports(1).catch((error) => showError(error.message)));
    });

    $("#warning-search").addEventListener("input", () => {
      window.clearTimeout(timer);
      timer = window.setTimeout(() => loadWarnings().catch((error) => showError(error.message)), 280);
    });
    $("#restriction-search").addEventListener("input", () => {
      window.clearTimeout(timer);
      timer = window.setTimeout(() => loadRestrictions().catch((error) => showError(error.message)), 280);
    });
    $("#appeal-status").addEventListener("change", () => loadAppeals().catch((error) => showError(error.message)));

    $("#analytics-apply").addEventListener("click", () => loadAnalytics().catch((error) => showError(error.message)));
    $("#analytics-user-load").addEventListener("click", () => loadUserAnalytics().catch((error) => showError(error.message)));
    $("#analytics-team-load").addEventListener("click", () => loadTeamAnalytics().catch((error) => showError(error.message)));

    $("#audit-apply").addEventListener("click", () => loadAudit(1).catch((error) => showError(error.message)));
    $("#audit-search").addEventListener("input", () => {
      window.clearTimeout(timer);
      timer = window.setTimeout(() => loadAudit(1).catch((error) => showError(error.message)), 300);
    });
    $("#audit-action").addEventListener("keydown", (event) => {
      if (event.key === "Enter") loadAudit(1).catch((error) => showError(error.message));
    });

    window.addEventListener("hashchange", () => {
      const section = location.hash.replace("#", "");
      if (titles[section] && section !== state.section) setSection(section, false);
    });
  }

  async function init() {
    wire();
    try {
      const user = await Api.get("/auth/me", { allowUnauthorized: true });
      Api.setUser(user);
      if (!user || user.role !== "Admin") {
        location.replace("dashboard.html");
        return;
      }
      state.admin = user;
      setAdminIdentity(user);
    } catch (error) {
      location.replace("/login?next=" + encodeURIComponent("/admin"));
      return;
    }

    const requested = location.hash.replace("#", "");
    checkHealth();
    setSection(titles[requested] ? requested : "overview", false);
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", init);
  } else {
    init();
  }
})();
