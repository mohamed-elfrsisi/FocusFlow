/* Focus Flow admin console. Privileged data and mutations are enforced by the API. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }

  const $ = (selector, root) => (root || document).querySelector(selector);
  const $$ = (selector, root) => Array.from((root || document).querySelectorAll(selector));
  const NF = new Intl.NumberFormat();

  const titles = {
    overview: [T("Admin.Nav.Overview"), T("Admin.Nav.Operations")],
    users: [T("Admin.Nav.Users"), T("Admin.Nav.AccountManagement")],
    teams: [T("Admin.Nav.Teams"), T("Admin.Nav.CommunityManagement")],
    reports: [T("Admin.Nav.Reports"), T("Admin.Nav.TrustSafety")],
    warnings: [T("Admin.Nav.Warnings"), T("Admin.Nav.TrustSafety")],
    restrictions: [T("Admin.Nav.Restrictions"), T("Admin.Nav.TrustSafety")],
    appeals: [T("Admin.Nav.Appeals"), T("Admin.Nav.TrustSafety")],
    analytics: [T("Admin.Nav.Analytics"), T("Admin.Nav.Intelligence")],
    performance: [T("Admin.Nav.Performance"), T("Admin.Nav.Intelligence")],
    audit: [T("Admin.Nav.ActivityLog"), T("Admin.Nav.Intelligence")],
    health: [T("Admin.Nav.SystemHealth"), T("Admin.Nav.System")],
    settings: [T("Admin.Nav.Settings"), T("Admin.Nav.System")]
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
    return (n >= 100 ? n.toFixed(0) : n.toFixed(1)) + T("Admin.Common.HoursShort");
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
    if (sec < 60) return T("Admin.Common.JustNow");
    if (sec < 3600) return T("Admin.Common.MinutesAgo", Math.floor(sec / 60));
    if (sec < 86400) return T("Admin.Common.HoursAgo", Math.floor(sec / 3600));
    if (sec < 604800) return T("Admin.Common.DaysAgo", Math.floor(sec / 86400));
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

  const STATUS_KEYS = {
    Active: "Admin.Common.Active",
    Suspended: "Admin.Common.Suspended",
    Banned: "Admin.Common.Banned",
    Locked: "Admin.Common.Locked",
    Ownerless: "Admin.Common.Ownerless",
    Pending: "Admin.Common.Pending",
    Escalated: "Admin.Common.Escalated",
    Resolved: "Admin.Common.Resolved",
    Dismissed: "Admin.Common.Dismissed",
    Approved: "Admin.Common.Approved",
    Rejected: "Admin.Common.Rejected",
    Expired: "Admin.Common.Expired",
    Ban: "Admin.Restrictions.Ban",
    Warning: "Admin.Common.Warning",
    Strike: "Admin.Common.Strike",
    Message: "Admin.Common.Message",
    Team: "Admin.Common.Team",
    ChannelMessage: "Admin.Target.ChannelMessage",
    DirectMessage: "Admin.Target.DirectMessage",
    User: "Admin.Common.User",
    Harassment: "Admin.Violation.Harassment",
    Spam: "Admin.Violation.Spam",
    HateSpeech: "Admin.Violation.HateSpeech",
    InappropriateContent: "Admin.Violation.Inappropriate",
    Impersonation: "Admin.Violation.Impersonation",
    Cheating: "Admin.Violation.Cheating",
    Other: "Admin.Violation.Other"
  };

  function statusLabel(value) {
    const s = String(value || "");
    if (s === "UnderReview") return T("Admin.Common.UnderReview");
    if (STATUS_KEYS[s]) return T(STATUS_KEYS[s]);
    return s.replace(/([a-z])([A-Z])/g, "$1 $2");
  }

  const ROLE_KEYS = { Admin: "Admin.Common.Admin", User: "Admin.Common.User", Owner: "Admin.Common.Owner", Member: "Admin.Team.Member" };
  const MODE_KEYS = { Pomodoro: "Admin.Team.ModePomodoro", Normal: "Admin.Team.ModeNormal", Closed: "Admin.Team.ModeClosed", Open: "Admin.Team.ModeOpen" };

  function roleLabel(value) {
    const key = ROLE_KEYS[String(value || "")];
    return key ? T(key) : value;
  }

  function modeLabel(value) {
    const key = MODE_KEYS[String(value || "")];
    return key ? T(key) : value;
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
      text: T("Admin.Common.PageOf", data.page, Math.max(1, data.totalPages), fmtNum(data.total))
    }));
    const actions = UI.el("div", { class: "admin-pager-actions" });
    const prev = UI.el("button", { class: "admin-page-btn", type: "button", text: T("Admin.Common.Previous") });
    prev.disabled = data.page <= 1;
    prev.addEventListener("click", () => onPage(data.page - 1));
    const next = UI.el("button", { class: "admin-page-btn", type: "button", text: T("Admin.Common.Next") });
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
    const name = user.fullName || user.name || T("Admin.Common.Administrator");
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
    Chart.defaults.color = isLightMode() ? "#6B6480" : "#B8AACF";
    Chart.defaults.borderColor = isLightMode() ? "rgba(74, 67, 54, 0.1)" : "rgba(255,255,255,.06)";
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
    const color = (options && options.color) || "#6D28D9";
    const fill = (options && options.fill) || "rgba(91,33,182,.16)";
    const isHorizontal = type === "bar" && options && options.horizontal;

    let dataset;
    if (type === "bar") {
      dataset = {
        label: (options && options.label) || T("Admin.Common.Value"),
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
        label: (options && options.label) || T("Admin.Common.Value"),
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
            backgroundColor: "#211A2D",
            borderColor: "#3A304A",
            borderWidth: 1,
            titleColor: "#F7F3FF",
            bodyColor: "#E9E2F8",
            padding: 10
          }
        },
        scales: scales
      }
    });
  }

  function drawDonut(id, segments) {
    if (!chartDefaults()) return;
    const canvas = $(id);
    if (!canvas) return;
    if (state.charts[id]) {
      state.charts[id].destroy();
      delete state.charts[id];
    }
    const total = (segments || []).reduce((acc, s) => acc + (s.value || 0), 0);
    const hasData = total > 0;
    const labels = hasData ? segments.map((s) => s.label) : [T("Admin.Common.NoData")];
    const values = hasData ? segments.map((s) => s.value) : [1];
    const colors = hasData ? segments.map((s) => s.color) : ["rgba(255,255,255,0.08)"];

    state.charts[id] = new Chart(canvas.getContext("2d"), {
      type: "doughnut",
      data: {
        labels: labels,
        datasets: [{
          data: values,
          backgroundColor: colors,
          borderColor: getComputedStyle(document.body).getPropertyValue("--a-surface").trim() || (isLightMode() ? "#FFFFFF" : "#171321"),
          borderWidth: hasData ? 3 : 0,
          borderRadius: hasData ? 6 : 0,
          hoverOffset: hasData ? 4 : 0
        }]
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        cutout: "72%",
        plugins: {
          legend: { display: false },
          tooltip: {
            enabled: hasData,
            backgroundColor: "#211A2D",
            borderColor: "#3A304A",
            borderWidth: 1,
            titleColor: "#F7F3FF",
            bodyColor: "#E9E2F8",
            padding: 10,
            callbacks: {
              label: (ctx) => {
                const val = ctx.parsed || 0;
                const pct = total ? Math.round((val / total) * 1000) / 10 : 0;
                return " " + fmtNum(val) + " (" + pct + "%)";
              }
            }
          }
        }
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
      settings: () => loadSettings()
    };
    const work = (loaders[name] || (() => Promise.resolve()))();
    if (work && typeof work.catch === "function") {
      work.catch((error) => {
        if (error && error.status === 401) return;
        showError(error.message || T("Admin.Common.LoadFailed"));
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
    try {
      const response = await fetch("/health", { headers: { Accept: "application/json" }, credentials: "same-origin" });
      const data = await response.json();
      return { healthy: response.ok && data.status === "Healthy", data: data, status: response.status };
    } catch (error) {
      return { healthy: false, data: { status: "Unreachable", application: "unknown", database: "unknown", detail: error.message }, status: 0 };
    }
  }

  // -------------------------------------------------------------------------
  // Overview
  // -------------------------------------------------------------------------
  async function loadOverview() {
    const [overview, reports, audit, globalRes, audienceRes, perfRes] = await Promise.all([
      Api.get("/admin/overview"),
      Api.get("/admin/moderation/reports" + query({ status: "Pending", pageSize: 5 })),
      Api.get("/admin/audit-logs" + query({ pageSize: 6 })),
      Api.get("/admin/analytics/global").catch(() => null),
      Api.get("/admin/analytics/audience").catch(() => null),
      Api.get("/admin/performance").catch(() => null)
    ]);

    $$("#overview-stats [data-stat]").forEach((node) => {
      const value = overview[node.dataset.stat];
      node.textContent = node.dataset.stat === "totalStudyHours" ? fmtHours(value) : fmtNum(value);
    });
    $$("#overview-pulse [data-stat]").forEach((node) => {
      node.textContent = fmtNum(overview[node.dataset.stat]);
    });

    const sub = {
      users: T("Admin.Common.SubUsers", fmtNum(overview.activeUsers), fmtNum(overview.suspendedUsers)),
      reports: T("Admin.Common.SubReports", fmtNum(overview.escalatedReports), fmtNum(overview.pendingAppeals)),
      tasks: T("Admin.Common.SubTasks", fmtNum(overview.totalTasks || 0), fmtNum(overview.pendingTasks || 0), fmtNum(overview.totalTasksCompleted || 0)),
      teams: T("Admin.Common.SubTeams", fmtNum(overview.activeTeams), fmtNum(overview.lockedTeams)),
      appeals: T("Admin.Common.SubAppeals", fmtNum(overview.pendingAppeals))
    };
    Object.entries(sub).forEach(([key, text]) => {
      const node = $('#overview-stats [data-sub="' + key + '"]');
      if (node) node.textContent = text;
    });

    updateNavCount("#nav-user-count", overview.totalUsers);
    updateNavCount("#nav-report-count", overview.pendingReports);
    updateNavCount("#nav-appeal-count", overview.pendingAppeals);

    renderOverviewHealth(overview);
    renderOverviewAnalytics(overview, globalRes, audienceRes, perfRes);

    const list = $("#overview-reports");
    UI.clear(list);
    if (!reports.items.length) {
      list.appendChild(UI.el("div", { class: "admin-empty", text: T("Admin.Common.ModerationClear") }));
    } else {
      reports.items.forEach((report) => {
        const row = UI.el("div", { class: "admin-list-row" });
        row.style.cursor = "pointer";
        row.appendChild(tag(statusLabel(report.targetType), "info"));
        const main = UI.el("div", { class: "admin-list-main" }, [
          UI.el("strong", { text: statusLabel(report.reason) + " · " + statusLabel(report.targetType) }),
          UI.el("small", { text: (report.reportedUserName || report.reporterName || T("Admin.Common.Unknown")) + " · " + fmtAgo(report.createdAt) })
        ]);
        row.appendChild(main);
        row.appendChild(tag(statusLabel(report.status), statusTone(report.status)));
        row.addEventListener("click", () => openReport(report.reportId));
        list.appendChild(row);
      });
    }

    renderAuditRows($("#overview-audit"), audit.items, 5);
  }

  function renderBreakdown(container, segments, total) {
    if (!container) return;
    UI.clear(container);
    segments.forEach((seg) => {
      const pct = total > 0 ? Math.round((seg.value / total) * 1000) / 10 : 0;
      const dot = UI.el("span", { class: "admin-breakdown-dot" });
      dot.style.background = seg.color;
      container.appendChild(UI.el("div", { class: "admin-breakdown-row" }, [
        UI.el("div", { class: "admin-breakdown-label" }, [dot, UI.el("span", { text: seg.label })]),
        UI.el("div", { class: "admin-breakdown-val" }, [
          UI.el("strong", { text: fmtNum(seg.value) }),
          UI.el("small", { text: pct + "%" })
        ])
      ]));
    });
  }

  function renderKpiTiles(container, tiles) {
    if (!container) return;
    UI.clear(container);
    tiles.forEach((t) => {
      container.appendChild(UI.el("div", { class: "admin-kpi-tile " + (t.tone || "") }, [
        UI.el("strong", { text: fmtNum(t.value) }),
        UI.el("span", { text: t.label })
      ]));
    });
  }

  function renderOverviewHealth(ov) {
    const regularActive = Math.max(0, (ov.activeUsers || 0) - (ov.adminUsers || 0));
    const userSegments = [
      { label: T("Admin.Kpi.ActiveMembers"), value: regularActive, color: "#4ADE9A" },
      { label: T("Admin.Kpi.Admins"), value: ov.adminUsers || 0, color: "#6D28D9" },
      { label: T("Admin.Kpi.Suspended"), value: ov.suspendedUsers || 0, color: "#F7B955" },
      { label: T("Admin.Kpi.Banned"), value: ov.bannedUsers || 0, color: "#FF6B6B" }
    ];
    drawDonut("#chart-overview-users", userSegments);
    const totalUsers = Math.max(0, ov.totalUsers || 0);
    const activePct = totalUsers > 0 ? Math.round(((ov.activeUsers || 0) / totalUsers) * 1000) / 10 : 0;
    const usersCenter = $("#ov-users-center");
    if (usersCenter) usersCenter.textContent = fmtNum(totalUsers);
    const usersSub = $("#ov-users-center-sub");
    if (usersSub) usersSub.textContent = T("Admin.Kpi.PercentActive", activePct);
    const usersBadge = $("#ov-users-badge");
    if (usersBadge) {
      usersBadge.textContent = "+" + fmtNum(ov.newUsersLast30Days || 0) + " " + T("Admin.Kpi.New30d");
      usersBadge.className = "admin-badge-pill " + (activePct >= 80 ? "ok" : "warn");
    }
    renderBreakdown($("#ov-users-breakdown"), userSegments, totalUsers);
    renderKpiTiles($("#ov-users-tiles"), [
      { label: T("Admin.Kpi.Active"), value: ov.activeUsers || 0, tone: "ok" },
      { label: T("Admin.Kpi.Suspended"), value: ov.suspendedUsers || 0, tone: "warn" },
      { label: T("Admin.Kpi.Banned"), value: ov.bannedUsers || 0, tone: "danger" }
    ]);
    const usersBar = $("#ov-users-bar");
    if (usersBar) usersBar.style.width = Math.min(100, activePct) + "%";
    const usersBarLabel = $("#ov-users-bar-label");
    if (usersBarLabel) usersBarLabel.textContent = T("Admin.Kpi.RatioOf", fmtNum(ov.activeUsers || 0), fmtNum(totalUsers), activePct);

    const safetySegments = [
      { label: T("Admin.Kpi.ActiveTeams"), value: ov.activeTeams || 0, color: "#4ADE9A" },
      { label: T("Admin.Kpi.LiveSessions"), value: ov.activeSessions || 0, color: "#5CC8FF" },
      { label: T("Admin.Kpi.PendingReports"), value: ov.pendingReports || 0, color: "#F7B955" },
      { label: T("Admin.Kpi.LockedTeams"), value: ov.lockedTeams || 0, color: "#FF6B6B" }
    ];
    drawDonut("#chart-overview-safety", safetySegments);
    const totalTeams = Math.max(0, ov.totalTeams || 0);
    const healthyTeamsPct = totalTeams > 0 ? Math.round(((ov.activeTeams || 0) / totalTeams) * 1000) / 10 : 100;
    const safetyCenter = $("#ov-safety-center");
    if (safetyCenter) safetyCenter.textContent = fmtNum(totalTeams);
    const safetySub = $("#ov-safety-center-sub");
    if (safetySub) safetySub.textContent = T("Admin.Kpi.LiveCount", fmtNum(ov.activeSessions || 0));
    const safetyBadge = $("#ov-safety-badge");
    if (safetyBadge) {
      const queueLoad = (ov.pendingReports || 0) + (ov.pendingAppeals || 0);
      safetyBadge.textContent = queueLoad === 0 ? T("Admin.Kpi.QueueClear") : T("Admin.Kpi.InQueue", fmtNum(queueLoad));
      safetyBadge.className = "admin-badge-pill " + (queueLoad === 0 ? "ok" : "warn");
    }
    const safetyTotal = safetySegments.reduce((a, s) => a + s.value, 0);
    renderBreakdown($("#ov-safety-breakdown"), safetySegments, safetyTotal);
    renderKpiTiles($("#ov-safety-tiles"), [
      { label: T("Admin.Kpi.ActiveTeams"), value: ov.activeTeams || 0, tone: "ok" },
      { label: T("Admin.Nav.Warnings"), value: ov.activeWarnings || 0, tone: "warn" },
      { label: T("Admin.Kpi.Locked"), value: ov.lockedTeams || 0, tone: "danger" }
    ]);
    const safetyBar = $("#ov-safety-bar");
    if (safetyBar) safetyBar.style.width = Math.min(100, healthyTeamsPct) + "%";
    const safetyBarLabel = $("#ov-safety-bar-label");
    if (safetyBarLabel) safetyBarLabel.textContent = totalTeams > 0 ? T("Admin.Kpi.RatioOf", fmtNum(ov.activeTeams || 0), fmtNum(totalTeams), healthyTeamsPct) : T("Admin.Kpi.NoTeamsYet");

    const insightsBox = $("#overview-insights");
    if (insightsBox) {
      UI.clear(insightsBox);
      const tasksPerUser = totalUsers > 0 ? (Math.round(((ov.totalTasksCompleted || 0) / totalUsers) * 10) / 10) : 0;
      const insights = [
        {
          color: "#4ADE9A",
          title: T("Admin.Audience.CommunityActivation", activePct),
          body: T("Admin.Audience.ActiveAccounts", fmtNum(ov.activeUsers || 0), fmtNum(ov.newUsersLast30Days || 0))
        },
        {
          color: (ov.pendingReports || 0) > 0 ? "#F7B955" : "#5CC8FF",
          title: (ov.pendingReports || 0) > 0 ? T("Admin.Kpi.ReportsAwaiting", fmtNum(ov.pendingReports)) : T("Admin.Common.TrustQueueClear"),
          body: T("Admin.Audience.ActiveWarnings", fmtNum(ov.activeWarnings || 0), fmtNum(ov.escalatedReports || 0), fmtNum(ov.pendingAppeals || 0))
        },
        {
          color: "#6D28D9",
          title: T("Admin.Insight.HoursLogged", fmtHours(ov.totalStudyHours || 0)),
          body: T("Admin.Insight.TasksSummary", fmtNum(ov.totalTasks || 0), fmtNum(ov.pendingTasks || 0), fmtNum(ov.totalTasksCompleted || 0), tasksPerUser, fmtNum(ov.totalMessages || 0))
        }
      ];
      insights.forEach((item) => {
        const dot = UI.el("span", { class: "admin-insight-badge" });
        dot.style.background = item.color;
        insightsBox.appendChild(UI.el("div", { class: "admin-insight-item" }, [
          dot,
          UI.el("div", {}, [
            UI.el("strong", { text: item.title }),
            UI.el("p", { text: item.body })
          ])
        ]));
      });
    }
  }

  function isLightMode() {
    return document.body.classList.contains("admin-light");
  }

  function renderApex(selector, options) {
    const host = $(selector);
    if (!host) return;
    if (!state.apexCharts) state.apexCharts = {};
    if (state.apexCharts[selector]) {
      state.apexCharts[selector].destroy();
      delete state.apexCharts[selector];
    }
    UI.clear(host);
    if (typeof ApexCharts === "undefined") {
      host.appendChild(UI.el("div", { class: "admin-empty", text: T("Admin.Chart.ChartOffline") }));
      return;
    }
    const light = isLightMode();
    if (window.FocusFlowI18n && Array.isArray(options.series)) {
      options.series = options.series.map((s) =>
        s && typeof s === "object" && s.name ? Object.assign({}, s, { name: window.FocusFlowI18n.t(s.name) }) : s
      );
    }
    options.theme = { mode: light ? "light" : "dark" };
    // Flat look: never let ApexCharts apply its gradient fill.
    options.fill = Object.assign({}, options.fill || {}, { type: "solid" });
    if (options.chart) options.chart.foreColor = light ? "#6B6480" : "#B8AACF";
    if (options.grid) options.grid.borderColor = light ? "rgba(66,52,24,0.10)" : "rgba(255,255,255,0.06)";
    if (options.tooltip) options.tooltip.theme = light ? "light" : "dark";
    const chart = new ApexCharts(host, options);
    state.apexCharts[selector] = chart;
    chart.render();
  }

  function renderOverviewAnalytics(ov, globalData, audienceData, perfData) {
    const regSeries = (globalData && globalData.registrationsTrend) || [];
    const actSeries = (globalData && globalData.activityTrend) || [];
    const trendLabels = (actSeries.length ? actSeries : regSeries).map((p) => p.label);
    const regMap = new Map(regSeries.map((p) => [p.label, p.value]));
    const actMap = new Map(actSeries.map((p) => [p.label, p.value]));

    if (trendLabels.length) {
      renderApex("#apex-overview-trend", {
        chart: { type: "area", height: 270, toolbar: { show: false }, background: "transparent", fontFamily: "inherit" },
        theme: { mode: "dark" },
        colors: ["#6D28D9", "#FFB703"],
        series: [
          { name: T("Admin.Chart.Registrations"), data: trendLabels.map((l) => regMap.get(l) || 0) },
          { name: T("Admin.Chart.PlatformActivity"), data: trendLabels.map((l) => actMap.get(l) || 0) }
        ],
        dataLabels: { enabled: false },
        stroke: { curve: "smooth", width: 2.5 },
        fill: { type: "solid", opacity: 0.16 },
        grid: { borderColor: "rgba(255,255,255,0.06)", strokeDashArray: 4 },
        xaxis: { categories: trendLabels, labels: { style: { colors: "#B8AACF", fontSize: "11px" }, rotate: 0 }, axisBorder: { show: false }, axisTicks: { show: false } },
        yaxis: { labels: { style: { colors: "#B8AACF", fontSize: "11px" }, formatter: (v) => Math.round(v) } },
        legend: { position: "top", horizontalAlign: "right", labels: { colors: "#E9E2F8" } },
        tooltip: { theme: "dark" }
      });
    } else {
      const host = $("#apex-overview-trend");
      if (host) { UI.clear(host); host.appendChild(UI.el("div", { class: "admin-empty", text: T("Admin.Chart.NoTrend") })); }
    }

    const countries = (audienceData && audienceData.countries ? audienceData.countries : []).slice(0, 10);
    if (countries.length) {
      renderApex("#apex-overview-countries", {
        chart: { type: "bar", height: 270, toolbar: { show: false }, background: "transparent", fontFamily: "inherit" },
        theme: { mode: "dark" },
        plotOptions: { bar: { horizontal: true, borderRadius: 6, barHeight: "62%", distributed: true } },
        colors: ["#4ADE9A", "#5CC8FF", "#6D28D9", "#F7B955", "#5B21B6", "#34D399", "#38BDF8", "#A78BFA", "#FBBF24", "#FB7185"],
        series: [{ name: T("Admin.Chart.Visitors"), data: countries.map((c) => c.visitors) }],
        dataLabels: { enabled: true, style: { colors: ["#F7F3FF"], fontSize: "11px" }, formatter: (val) => fmtNum(val) },
        grid: { borderColor: "rgba(255,255,255,0.06)", xaxis: { lines: { show: true } }, yaxis: { lines: { show: false } } },
        xaxis: { categories: countries.map((c) => (c.countryCode && c.countryCode !== "??" ? c.countryCode + " · " : "") + c.country), labels: { style: { colors: "#B8AACF", fontSize: "11px" } } },
        yaxis: { labels: { style: { colors: "#F7F3FF", fontSize: "11.5px" } } },
        legend: { show: false },
        tooltip: { theme: "dark" }
      });
    } else {
      const host = $("#apex-overview-countries");
      if (host) { UI.clear(host); host.appendChild(UI.el("div", { class: "admin-empty", text: T("Admin.Chart.NoCountryVisits") })); }
    }

    const features = (globalData && globalData.featureUsage) || [];
    if (features.length) {
      renderApex("#apex-overview-features", {
        chart: { type: "bar", height: 270, toolbar: { show: false }, background: "transparent", fontFamily: "inherit" },
        theme: { mode: "dark" },
        plotOptions: { bar: { borderRadius: 7, columnWidth: "48%", distributed: true } },
        colors: ["#5B21B6", "#4ADE9A", "#5CC8FF", "#F7B955", "#6D28D9", "#FB7185"],
        series: [{ name: T("Admin.Chart.Actions"), data: features.map((f) => f.count) }],
        dataLabels: { enabled: true, style: { colors: ["#F7F3FF"], fontSize: "11px" } },
        grid: { borderColor: "rgba(255,255,255,0.06)", strokeDashArray: 4 },
        xaxis: { categories: features.map((f) => f.feature), labels: { style: { colors: "#B8AACF", fontSize: "11px" } }, axisBorder: { show: false } },
        yaxis: { labels: { style: { colors: "#B8AACF", fontSize: "11px" }, formatter: (v) => Math.round(v) } },
        legend: { show: false },
        tooltip: { theme: "dark" }
      });
    } else {
      const host = $("#apex-overview-features");
      if (host) { UI.clear(host); host.appendChild(UI.el("div", { class: "admin-empty", text: T("Admin.Chart.NoFeatureUsage") })); }
    }

    renderOverviewFlowchart(ov);
    renderOverviewPeakHours(globalData);
    renderOverviewRuntimeStrip(perfData);
  }

  function renderOverviewPeakHours(globalData) {
    const peakHours = (globalData && globalData.peakHours) || [];
    const peakBadge = $("#ov-peak-badge");
    if (peakBadge) {
      const busiest = peakHours.reduce((best, point) => (!best || (point.value || 0) > (best.value || 0) ? point : best), null);
      peakBadge.textContent = busiest && (busiest.value || 0) > 0
        ? T("Admin.Chart.PeakLoad", busiest.label, fmtNum(busiest.value))
        : T("Admin.Chart.NoHourlyTraffic");
    }
    if (peakHours.length) {
      const maxVal = Math.max(...peakHours.map((p) => p.value || 0));
      renderApex("#apex-overview-peakhours", {
        chart: { type: "bar", height: 240, toolbar: { show: false }, background: "transparent", fontFamily: "inherit" },
        theme: { mode: "dark" },
        plotOptions: { bar: { borderRadius: 4, columnWidth: "60%", distributed: true } },
        colors: peakHours.map((p) => (p.value === maxVal && maxVal > 0 ? "#F7B955" : "#5B21B6")),
        series: [{ name: T("Admin.Chart.Events"), data: peakHours.map((p) => p.value) }],
        dataLabels: { enabled: false },
        grid: { borderColor: "rgba(255,255,255,0.06)", strokeDashArray: 4 },
        xaxis: { categories: peakHours.map((p) => p.label.slice(0, 2)), labels: { style: { colors: "#B8AACF", fontSize: "10.5px" } }, axisBorder: { show: false } },
        yaxis: { labels: { style: { colors: "#B8AACF", fontSize: "11px" }, formatter: (v) => Math.round(v) } },
        legend: { show: false },
        tooltip: {
          theme: "dark",
          x: { formatter: (val) => val + ":00 UTC" },
          y: { formatter: (val) => fmtNum(val) + " events" }
        }
      });
    } else {
      const host = $("#apex-overview-peakhours");
      if (host) { UI.clear(host); host.appendChild(UI.el("div", { class: "admin-empty", text: T("Admin.Chart.NoHourlyShort") })); }
    }
  }

  function renderOverviewRuntimeStrip(perf) {
    if (!perf) return;
    const dbEl = $("#ov-db-latency");
    if (dbEl) dbEl.textContent = perf.healthHealthy ? fmtMs(perf.dbLatencyMs || 0) : T("Admin.Perf.Unreachable");
    const rpmEl = $("#ov-rpm");
    if (rpmEl) rpmEl.textContent = (perf.requestsPerMinute || 0).toFixed(2);
    const p95Sub = $("#ov-p95-sub");
    if (p95Sub) p95Sub.textContent = T("Admin.Perf.P95ErrLine", fmtMs(perf.p95Ms || 0), fmtPct(perf.errorRate || 0));
    const memEl = $("#ov-mem");
    if (memEl) memEl.textContent = fmtBytes(perf.processMemoryBytes || 0);
    const upSub = $("#ov-uptime-sub");
    if (upSub) upSub.textContent = T("Admin.Perf.UptimeLine", (perf.uptimeHours || 0).toFixed(2), fmtNum(perf.threadCount || 0));
  }

  async function renderOverviewFlowchart(ov) {
    const host = $("#overview-flowchart");
    if (!host) return;
    if (typeof mermaid === "undefined") {
      host.textContent = T("Admin.Chart.FlowchartOffline");
      return;
    }
    try {
      mermaid.initialize({
        startOnLoad: false,
        theme: isLightMode() ? "default" : "dark",
        themeVariables: isLightMode()
          ? { primaryColor: "#F2EDF9", primaryTextColor: "#1D1430", primaryBorderColor: "#5B21B6", lineColor: "#5B21B6", fontSize: "12px" }
          : {
              primaryColor: "#211A2D",
              primaryTextColor: "#F7F3FF",
              primaryBorderColor: "#5B21B6",
              lineColor: "#6D28D9",
              secondaryColor: "#171321",
              tertiaryColor: "#171321",
              fontSize: "12px"
            },
        flowchart: { curve: "basis", htmlLabels: false }
      });
      const graph = [
        "flowchart LR",
        "  A[\"" + T("Admin.Chart.NodeUsers", fmtNum(ov.totalUsers || 0)) + "\"] --> B[\"" + T("Admin.Chart.NodeTeams", fmtNum(ov.totalTeams || 0)) + "\"]",
        "  A --> C[\"" + T("Admin.Chart.NodeFocus", fmtNum(ov.activeSessions || 0)) + "\"]",
        "  B --> C",
        "  C --> D[\"" + T("Admin.Chart.NodeTasks", fmtNum(ov.totalTasks || 0), fmtNum(ov.totalTasksCompleted || 0)) + "\"]",
        "  B --> E[\"" + T("Admin.Chart.NodeChat", fmtNum(ov.totalMessages || 0)) + "\"]",
        "  E --> F[\"" + T("Admin.Chart.NodeReports", fmtNum(ov.pendingReports || 0)) + "\"]",
        "  F --> G[\"" + T("Admin.Chart.NodeWarnings", fmtNum(ov.activeWarnings || 0)) + "\"]"
      ].join("\n");
      const id = "ff-flow-" + Date.now();
      const result = await mermaid.render(id, graph);
      host.innerHTML = result.svg;
    } catch {
      host.textContent = T("Admin.Chart.FlowchartFailed");
    }
  }

  function renderAuditRows(body, items, columns) {
    if (!body) return;
    body.replaceChildren();
    if (!items || !items.length) {
      emptyRow(body, columns || 5, T("Admin.Common.NoActivity"));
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
      emptyRow(body, 8, T("Admin.Common.NoUsersMatch"));
    } else {
      data.items.forEach((user) => {
        const row = UI.el("tr", { class: "clickable" });
        row.addEventListener("click", () => openUser(user.userId));
        row.appendChild(cell(user.fullName, user.email));
        const role = UI.el("td");
        role.appendChild(tag(roleLabel(user.role), user.role === "Admin" ? "admin" : "neutral"));
        row.appendChild(role);
        const status = UI.el("td");
        status.appendChild(tag(statusLabel(user.accountStatus), statusTone(user.accountStatus)));
        row.appendChild(status);
        row.appendChild(textCell(fmtNum(user.teamCount)));
        row.appendChild(textCell(fmtNum(user.reportCount)));
        row.appendChild(textCell(fmtNum(user.warningCount) + (user.strikeCount ? " (" + user.strikeCount + " " + T("Admin.Common.Strike") + ")" : "")));
        row.appendChild(textCell(fmtDate(user.createdAt)));
        const action = UI.el("td");
        const button = UI.el("button", { class: "admin-btn ghost sm", type: "button", text: T("Admin.Common.Manage") });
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
      UI.el("small", { text: user.email + " · " + roleLabel(user.role) })
    ]));
    head.appendChild(tag(statusLabel(user.accountStatus), statusTone(user.accountStatus)));
    body.appendChild(head);

    const grid = UI.el("div", { class: "admin-detail-grid" });
    [
      [T("Admin.Team.Teams"), fmtNum(user.teamCount)],
      [T("Admin.Team.Messages"), fmtNum(user.messageCount)],
      [T("Admin.Team.Reports"), fmtNum(user.reportCount)],
      [T("Admin.Report.Warnings"), fmtNum(user.warningCount)],
      [T("Admin.Report.Strikes"), fmtNum(user.strikeCount)],
      [T("Admin.Team.Study"), fmtHours(user.totalStudyHours)],
      [T("Admin.User.CompletedTasks"), fmtNum(user.completedTasks)],
      [T("Admin.User.PendingTasks"), fmtNum(user.pendingTasks)],
      [T("Admin.User.ActiveDays"), fmtNum(user.activeDays)]
    ].forEach(([label, value]) => {
      grid.appendChild(UI.el("div", {}, [UI.el("span", { text: label }), UI.el("strong", { text: value })]));
    });
    body.appendChild(grid);

    const meta = UI.el("div", { class: "admin-detail-list" });
    meta.appendChild(UI.el("div", { class: "admin-detail-item", html: "<strong>" + T("Admin.User.Joined") + "</strong> " + fmtDate(user.createdAt) }));
    meta.appendChild(UI.el("div", { class: "admin-detail-item", html: "<strong>" + T("Admin.User.LastLogin") + "</strong> " + fmtAgo(user.lastLoginAt) }));
    meta.appendChild(UI.el("div", { class: "admin-detail-item", html: "<strong>" + T("Admin.User.LastActive") + "</strong> " + fmtAgo(user.lastActiveAt) }));
    meta.appendChild(UI.el("div", { class: "admin-detail-item", html: "<strong>" + T("Admin.User.EmailLabel") + "</strong> " + (user.emailVerified ? T("Admin.Common.Verified") : T("Admin.Common.NotVerified")) }));
    body.appendChild(meta);

    if (user.teams && user.teams.length) {
      body.appendChild(detailSection(T("Admin.Nav.Teams"), user.teams.map((team) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>" + escapeHtml(team.teamName) + "</strong> · " + escapeHtml(roleLabel(team.role)) + " <small>" + fmtNum(team.totalCompleted) + " " + T("Admin.Users.TeamRow", fmtNum(team.totalCompleted), fmtDate(team.joinedAt)) + " " + "</small>" })
      )));
    }

    if (user.warnings && user.warnings.length) {
      body.appendChild(detailSection(T("Admin.Report.Warnings"), user.warnings.map((warning) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>#" + warning.warningNumber + " " + escapeHtml(warning.violationType) + (warning.isStrike ? " " + T("Admin.Common.StrikeSuffix") : "") + "</strong> <small>" + escapeHtml(warning.reason) + " · " + fmtDateTime(warning.issuedAt) + "</small>" })
      )));
    }

    if (user.reports && user.reports.length) {
      body.appendChild(detailSection(T("Admin.Report.Related"), user.reports.map((report) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>#" + report.reportId + " " + escapeHtml(report.reason) + "</strong> <small>" + escapeHtml(statusLabel(report.status)) + " · " + fmtDate(report.createdAt) + "</small>" })
      )));
    }

    if (user.auditHistory && user.auditHistory.length) {
      body.appendChild(detailSection(T("Admin.User.AuditHistory"), user.auditHistory.map((log) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>" + escapeHtml(log.action) + "</strong> <small>" + fmtDateTime(log.createdAt) + " · " + escapeHtml(log.adminEmail) + "</small>" })
      )));
    }

    const actions = UI.el("div", { class: "admin-action-grid" });
    const isActive = user.isActive;
    actions.appendChild(actionButton(user.role === "Admin" ? T("Admin.User.Demote") : T("Admin.User.Promote"), () => changeRole(user, user.role === "Admin" ? "User" : "Admin")));
    if (isActive) {
      actions.appendChild(actionButton(T("Admin.User.Suspend"), () => suspendUser(user)));
      actions.appendChild(actionButton(T("Admin.User.Ban"), () => banUser(user)));
      actions.appendChild(actionButton(T("Admin.User.DeleteAnonymize"), () => deleteUser(user), "danger"));
    } else {
      actions.appendChild(actionButton(T("Admin.User.Restore"), () => restoreUser(user)));
    }
    actions.appendChild(actionButton(T("Admin.User.OpenAnalytics"), () => { controller.close(); $("#analytics-user-id").value = user.userId; setSection("analytics", true); $("#analytics-user-load").click(); }));
    body.appendChild(UI.el("div", { class: "admin-detail-section" }, [UI.el("h3", { text: T("Admin.Common.Actions") }), actions]));

    const controller = UI.modal({ title: T("Admin.Audience.UserLabel", user.fullName), size: "lg", body: body });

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
      title: role === "Admin" ? T("Admin.Users.PromoteConfirm") : T("Admin.Users.DemoteConfirm"),
      message: T("Admin.Users.RoleChangeMessage", user.fullName, user.email, role === "Admin" ? T("Admin.Users.BecomesAdmin") : T("Admin.Users.BecomesUser")),
      confirmLabel: role === "Admin" ? T("Admin.Users.PromoteAction") : T("Admin.Users.DemoteAction"),
      danger: false
    });
    if (!confirmed) return;
    try {
      await Api.post("/admin/users/" + encodeURIComponent(user.userId) + "/role", { role: role });
      UI.toast(T("Admin.User.RoleUpdated"), "success");
      loadUsers();
      loadOverview().catch(() => {});
      $$(".modal-backdrop").forEach((node) => node.remove());
    } catch (error) {
      showError(error.message);
    }
  }

  function suspendUser(user) {
    const form = formNode([
      field(T("Admin.Common.Reason"), UI.el("textarea", { name: "reason", placeholder: T("Admin.User.SuspendReason") })),
      field(T("Admin.Users.SuspendDays"), UI.el("input", { name: "days", type: "number", min: "1", max: "365", placeholder: "7" }))
    ]);
    UI.modal({
      title: T("Admin.User.Suspend") + " — " + user.fullName,
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Admin.User.Suspend"),
          className: "btn-danger",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            const days = form.querySelector('[name="days"]').value;
            if (reason.length < 3) { UI.toast(T("Admin.User.ReasonRequired"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/users/" + encodeURIComponent(user.userId) + "/suspend", { reason: reason, days: days ? Number(days) : null });
              UI.toast(T("Admin.User.Suspended"), "success");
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
      field(T("Admin.Common.Reason"), UI.el("textarea", { name: "reason", placeholder: T("Admin.User.BanReason") }))
    ]);
    UI.modal({
      title: T("Admin.User.Ban") + " — " + user.fullName,
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Admin.User.Ban"),
          className: "btn-danger",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast(T("Admin.User.ReasonRequired"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/users/" + encodeURIComponent(user.userId) + "/ban", { reason: reason });
              UI.toast(T("Admin.User.Banned"), "success");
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
    const form = formNode([field(T("Admin.Common.Reason"), UI.el("textarea", { name: "reason", placeholder: T("Admin.User.RestoreReason") }))]);
    UI.modal({
      title: T("Admin.User.Restore") + " — " + user.fullName,
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Admin.User.Restore"),
          className: "btn-primary",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast(T("Admin.User.ReasonRequired"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/users/" + encodeURIComponent(user.userId) + "/restore", { reason: reason });
              UI.toast(T("Admin.User.Restored"), "success");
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
    const form = formNode([field(T("Admin.Common.Reason"), UI.el("textarea", { name: "reason", placeholder: T("Admin.User.DeleteReason") }))]);
    form.appendChild(UI.el("p", { class: "admin-note", text: T("Admin.User.DeleteHint") }));
    UI.modal({
      title: T("Admin.User.DeleteAnonymize") + " — " + user.fullName,
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Admin.Users.DeleteConfirm"),
          className: "btn-danger",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast(T("Admin.User.ReasonRequired"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.del("/admin/users/" + encodeURIComponent(user.userId) + "?reason=" + encodeURIComponent(reason));
              UI.toast(T("Admin.User.Anonymized"), "success");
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
      field(T("Admin.Users.FullName"), UI.el("input", { name: "fullName", type: "text", placeholder: T("Admin.User.NamePlaceholder") })),
      field(T("Admin.Common.Email"), UI.el("input", { name: "email", type: "email", placeholder: T("Admin.User.EmailPlaceholder") })),
      field(T("Admin.Users.TempPassword"), UI.el("input", { name: "password", type: "password", placeholder: T("Admin.User.AtLeast8") })),
      field(T("Admin.Common.Role"), UI.el("select", { name: "role" }, [UI.el("option", { value: "User", text: T("Admin.Common.User") }), UI.el("option", { value: "Admin", text: T("Admin.Common.Admin") })]))
    ]);
    UI.modal({
      title: T("Admin.Users.CreateAccount"),
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Admin.Common.Create"),
          className: "btn-primary",
          onClick: async ({ close, button }) => {
            const payload = {
              fullName: form.querySelector('[name="fullName"]').value.trim(),
              email: form.querySelector('[name="email"]').value.trim(),
              password: form.querySelector('[name="password"]').value,
              role: form.querySelector('[name="role"]').value
            };
            if (!payload.fullName || !payload.email || payload.password.length < 8) { UI.toast(T("Admin.Users.CreateInvalid"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/users", payload);
              UI.toast(T("Admin.User.Created"), "success");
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
      emptyRow(body, 8, T("Admin.Common.NoTeamsMatch"));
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
    head.appendChild(UI.el("div", {}, [UI.el("strong", { text: team.teamName }), UI.el("small", { text: T("Admin.Team.HeadMeta", modeLabel(team.studyMode), modeLabel(team.accessMode), team.ownerName) })]));
    head.appendChild(tag(team.isLocked ? T("Admin.Common.Locked") : team.isOwnerless ? T("Admin.Common.Ownerless") : T("Admin.Common.Active"), team.isLocked ? "danger" : team.isOwnerless ? "warn" : "success"));
    body.appendChild(head);

    const grid = UI.el("div", { class: "admin-detail-grid" });
    [
      [T("Admin.Common.Members"), fmtNum(team.memberCount)],
      [T("Admin.Common.Messages"), fmtNum(team.totalMessages)],
      [T("Admin.Team.Study"), fmtHours(team.studyHours)],
      [T("Admin.Kpi.TasksDone"), fmtNum(team.completedTeamTasks) + " / " + fmtNum(team.totalTeamTasks)],
      [T("Admin.Common.Reports"), fmtNum(team.reportCount)],
      [T("Admin.Common.Created"), fmtDate(team.createdAt)]
    ].forEach(([label, value]) => grid.appendChild(UI.el("div", {}, [UI.el("span", { text: label }), UI.el("strong", { text: value })])));
    body.appendChild(grid);

    if (team.lockReason) {
      body.appendChild(UI.el("p", { class: "admin-note", text: T("Admin.Team.LockReasonLine", team.lockReason) }));
    }

    if (team.members && team.members.length) {
      body.appendChild(detailSection(T("Admin.Common.Members"), team.members.map((member) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>" + escapeHtml(member.fullName) + "</strong> · " + escapeHtml(roleLabel(member.role)) + " <small>" + escapeHtml(member.email) + " · " + fmtNum(member.totalCompleted) + " " + T("Admin.Team.MemberTasks", fmtNum(member.totalCompleted)) + " · " + escapeHtml(statusLabel(member.accountStatus)) + "</small>" })
      )));
    }

    if (team.reports && team.reports.length) {
      body.appendChild(detailSection(T("Admin.Common.Reports"), team.reports.map((report) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>#" + report.reportId + " " + escapeHtml(report.reason) + "</strong> <small>" + escapeHtml(statusLabel(report.status)) + " · " + fmtDate(report.createdAt) + "</small>" })
      )));
    }

    const actions = UI.el("div", { class: "admin-action-grid" });
    actions.appendChild(teamAction(T("Admin.Team.Edit"), () => openEditTeam(team)));
    actions.appendChild(teamAction(T("Admin.Team.AddMember"), () => openAddTeamMember(team)));
    if (team.isLocked) actions.appendChild(teamAction(T("Admin.Team.Unlock"), () => lockTeam(team, false)));
    else actions.appendChild(teamAction(T("Admin.Team.Lock"), () => lockTeam(team, true)));
    actions.appendChild(teamAction(T("Admin.Team.Transfer"), () => transferTeam(team)));
    if ((team.members || []).some((m) => m.role !== "Owner")) {
      actions.appendChild(teamAction(T("Admin.Team.RemoveMember"), () => openRemoveTeamMember(team)));
    }
    actions.appendChild(teamAction(T("Admin.Team.Delete"), () => deleteTeam(team), "danger"));
    body.appendChild(UI.el("div", { class: "admin-detail-section" }, [UI.el("h3", { text: T("Admin.Common.Actions") }), actions]));

    UI.modal({ title: T("Admin.Audience.TeamLabel", team.teamName), size: "lg", body: body });

    function teamAction(label, handler, tone) {
      const button = UI.el("button", { class: "admin-btn " + (tone === "danger" ? "danger" : "ghost") + " sm", type: "button", text: label });
      button.addEventListener("click", handler);
      return button;
    }
  }

  function openCreateTeam() {
    const form = formNode([
      field(T("Admin.Team.Name"), UI.el("input", { type: "text", name: "teamName", placeholder: T("Admin.Team.NamePlaceholder"), required: "required" })),
      field(T("Admin.Team.OwnerId"), UI.el("input", { type: "text", name: "ownerUserId", placeholder: T("Admin.Team.OwnerIdPlaceholder"), required: "required" })),
      field(T("Admin.Team.StudyMode"), UI.el("select", { name: "studyMode" }, [
        UI.el("option", { value: "Pomodoro", text: T("Admin.Team.ModePomodoro") }),
        UI.el("option", { value: "Normal", text: T("Admin.Team.ModeNormal") })
      ])),
      field(T("Admin.Team.AccessMode"), UI.el("select", { name: "accessMode" }, [
        UI.el("option", { value: "Closed", text: T("Admin.Team.ModeClosed") }),
        UI.el("option", { value: "Open", text: T("Admin.Team.ModeOpen") })
      ]))
    ]);
    UI.modal({
      title: T("Admin.Team.Create"),
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Admin.Team.Create"),
          className: "btn-primary",
          onClick: async ({ close, button }) => {
            const teamName = form.querySelector('[name="teamName"]').value.trim();
            const ownerUserId = form.querySelector('[name="ownerUserId"]').value.trim();
            const studyMode = form.querySelector('[name="studyMode"]').value;
            const accessMode = form.querySelector('[name="accessMode"]').value;
            if (teamName.length < 3 || !ownerUserId) { UI.toast(T("Admin.Team.CreateRequired"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/teams", { teamName, ownerUserId, studyMode, accessMode });
              UI.toast(T("Admin.Team.CreatedToast"), "success");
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

  function openEditTeam(team) {
    const form = formNode([
      field(T("Admin.Team.Name"), UI.el("input", { type: "text", name: "teamName", value: team.teamName || "" })),
      field(T("Admin.Team.StudyMode"), UI.el("select", { name: "studyMode" }, [
        UI.el("option", { value: "Pomodoro", text: T("Admin.Team.ModePomodoro"), selected: team.studyMode === "Pomodoro" ? "selected" : null }),
        UI.el("option", { value: "Normal", text: T("Admin.Team.ModeNormal"), selected: team.studyMode === "Normal" ? "selected" : null })
      ])),
      field(T("Admin.Team.AccessMode"), UI.el("select", { name: "accessMode" }, [
        UI.el("option", { value: "Closed", text: T("Admin.Team.ModeClosed"), selected: team.accessMode === "Closed" ? "selected" : null }),
        UI.el("option", { value: "Open", text: T("Admin.Team.ModeOpen"), selected: team.accessMode === "Open" ? "selected" : null })
      ])),
      field(T("Admin.Common.Reason"), UI.el("textarea", { name: "reason", placeholder: T("Admin.Team.EditReasonPlaceholder") }))
    ]);
    UI.modal({
      title: T("Admin.Team.Edit") + " — " + team.teamName,
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Admin.Common.SaveChanges"),
          className: "btn-primary",
          onClick: async ({ close, button }) => {
            const teamName = form.querySelector('[name="teamName"]').value.trim();
            const studyMode = form.querySelector('[name="studyMode"]').value;
            const accessMode = form.querySelector('[name="accessMode"]').value;
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (teamName.length < 3 || reason.length < 3) { UI.toast(T("Admin.Team.NameAndReasonRequired"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.put("/admin/teams/" + team.teamId, { teamName, studyMode, accessMode, reason });
              UI.toast(T("Admin.Team.Updated"), "success");
              close();
              loadTeams();
              openTeam(team.teamId).catch(() => {});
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

  function openAddTeamMember(team) {
    const form = formNode([
      field(T("Admin.Team.UserId"), UI.el("input", { type: "text", name: "userId", placeholder: T("Admin.Team.OwnerIdPlaceholder") })),
      field(T("Admin.Common.Reason"), UI.el("textarea", { name: "reason", placeholder: T("Admin.Team.AddReasonPlaceholder") }))
    ]);
    UI.modal({
      title: T("Admin.Audience.AddMemberTo", team.teamName),
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Admin.Team.AddMember"),
          className: "btn-primary",
          onClick: async ({ close, button }) => {
            const userId = form.querySelector('[name="userId"]').value.trim();
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (!userId || reason.length < 3) { UI.toast(T("Admin.Team.IdAndReasonRequired"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/teams/" + team.teamId + "/members", { userId, reason });
              UI.toast(T("Admin.Team.MemberAdded"), "success");
              close();
              loadTeams();
              openTeam(team.teamId).catch(() => {});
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

  function openRemoveTeamMember(team) {
    const nonOwners = (team.members || []).filter((m) => m.role !== "Owner");
    const options = nonOwners.map((m) => UI.el("option", { value: m.userId, text: m.fullName + " · " + m.email }));
    const form = formNode([
      field(T("Admin.Team.Member"), UI.el("select", { name: "userId" }, options)),
      field(T("Admin.Common.Reason"), UI.el("textarea", { name: "reason", placeholder: T("Admin.Team.RemoveReasonPlaceholder") }))
    ]);
    UI.modal({
      title: T("Admin.Audience.RemoveMemberFrom", team.teamName),
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Admin.Team.RemoveMember"),
          className: "btn-danger",
          onClick: async ({ close, button }) => {
            const userId = form.querySelector('[name="userId"]').value;
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast(T("Admin.User.ReasonRequired"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.del("/admin/teams/" + team.teamId + "/members/" + encodeURIComponent(userId) + "?reason=" + encodeURIComponent(reason));
              UI.toast(T("Admin.Team.MemberRemoved"), "success");
              close();
              loadTeams();
              openTeam(team.teamId).catch(() => {});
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

  function lockTeam(team, lock) {
    const form = formNode([field(T("Admin.Common.Reason"), UI.el("textarea", { name: "reason", placeholder: lock ? T("Admin.Team.LockReasonPlaceholder") : T("Admin.Team.UnlockReasonPlaceholder") }))]);
    UI.modal({
      title: lock ? T("Admin.Team.LockTitle", team.teamName) : T("Admin.Team.UnlockTitle", team.teamName),
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: lock ? T("Admin.Team.Lock") : T("Admin.Team.Unlock"),
          className: lock ? "btn-danger" : "btn-primary",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast(T("Admin.User.ReasonRequired"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/teams/" + team.teamId + "/" + (lock ? "lock" : "unlock"), { reason: reason });
              UI.toast(lock ? T("Admin.Team.LockedToast") : T("Admin.Team.UnlockedToast"), "success");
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
      field(T("Admin.Team.NewOwner"), UI.el("select", { name: "owner" }, options)),
      field(T("Admin.Common.Reason"), UI.el("textarea", { name: "reason", placeholder: T("Admin.Team.TransferReasonPlaceholder") }))
    ]);
    if (!options.length) {
      UI.toast(T("Admin.Team.NoMembersToTransfer"), "error");
      return;
    }
    UI.modal({
      title: T("Admin.Team.Transfer") + " — " + team.teamName,
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Admin.Team.TransferAction"),
          className: "btn-primary",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast(T("Admin.User.ReasonRequired"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/teams/" + team.teamId + "/transfer-ownership", { newOwnerUserId: form.querySelector('[name="owner"]').value, reason: reason });
              UI.toast(T("Admin.Team.Transferred"), "success");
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
    const form = formNode([field(T("Admin.Common.Reason"), UI.el("textarea", { name: "reason", placeholder: T("Admin.User.DeleteReason") }))]);
    form.appendChild(UI.el("p", { class: "admin-note", text: T("Admin.Team.DeleteHint") }));
    UI.modal({
      title: T("Admin.Team.Delete") + " — " + team.teamName,
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Admin.Team.Delete"),
          className: "btn-danger",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast(T("Admin.User.ReasonRequired"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.del("/admin/teams/" + team.teamId + "?reason=" + encodeURIComponent(reason));
              UI.toast(T("Admin.Team.Deleted"), "success");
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
      emptyRow(body, 8, T("Admin.Common.NoReportsMatch"));
    } else {
      data.items.forEach((report) => {
        const row = UI.el("tr", { class: "clickable" });
        row.addEventListener("click", () => openReport(report.reportId));
        row.appendChild(textCell("#" + report.reportId));
        row.appendChild(textCell(statusLabel(report.targetType) + " #" + report.targetId));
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
    head.appendChild(UI.el("div", {}, [UI.el("strong", { text: T("Admin.Reports.HeadTitle", report.reportId, statusLabel(report.reason)) }), UI.el("small", { text: statusLabel(report.targetType) + " · " + report.reporterName + " · " + fmtDateTime(report.createdAt) })]));
    head.appendChild(tag(statusLabel(report.status), statusTone(report.status)));
    body.appendChild(head);

    const grid = UI.el("div", { class: "admin-detail-grid" });
    [
      [T("Admin.Reports.ReportedUser"), report.reportedUserName || "—"],
      [T("Admin.Reports.ReportedStatus"), statusLabel(detail.reportedUserStatus) || "—"],
      [T("Admin.Common.Team"), report.teamName || "—"],
      [T("Admin.Common.Message"), report.targetType === "Team" ? "—" : "#" + report.targetId],
      [T("Admin.Reports.Reviewed"), report.reviewedAt ? fmtDateTime(report.reviewedAt) : "—"],
      [T("Admin.Reports.Decision"), report.adminDecision || "—"]
    ].forEach(([label, value]) => grid.appendChild(UI.el("div", {}, [UI.el("span", { text: label }), UI.el("strong", { text: value })])));
    body.appendChild(grid);

    if (detail.reportedMessage) {
      body.appendChild(UI.el("div", { class: "admin-detail-section" }, [
        UI.el("h3", { text: T("Admin.Reports.ReportedMessage") }),
        UI.el("div", { class: "admin-message reported" }, [
          UI.el("strong", { text: report.reportedUserName || T("Admin.Common.Unknown") }),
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
      body.appendChild(UI.el("div", { class: "admin-detail-section" }, [UI.el("h3", { text: T("Admin.Reports.MessageContext") }), context]));
    }

    if (detail.reportedUserWarnings && detail.reportedUserWarnings.length) {
      body.appendChild(detailSection(T("Admin.Reports.ReportedWarnings"), detail.reportedUserWarnings.map((warning) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>#" + warning.warningNumber + " " + escapeHtml(warning.violationType) + (warning.isStrike ? " " + T("Admin.Common.StrikeSuffix") : "") + "</strong> <small>" + escapeHtml(warning.reason) + " · " + escapeHtml(warning.status) + " · " + fmtDate(warning.issuedAt) + "</small>" })
      )));
    }

    if (detail.relatedReports && detail.relatedReports.length) {
      body.appendChild(detailSection(T("Admin.Report.Related"), detail.relatedReports.map((related) =>
        UI.el("div", { class: "admin-detail-item", html: "<strong>#" + related.reportId + " " + escapeHtml(related.reason) + "</strong> <small>" + escapeHtml(statusLabel(related.status)) + " · " + fmtDate(related.createdAt) + "</small>" })
      )));
    }

    if (detail.note) {
      body.appendChild(UI.el("p", { class: "admin-note", text: detail.note }));
    }

    const actions = UI.el("div", { class: "admin-action-grid" });
    const buttons = [
      ["Admin.Mod.UnderReview", "underreview", "ghost"],
      ["Admin.Mod.Resolve", "resolve", "primary"],
      ["Admin.Mod.Dismiss", "dismiss", "ghost"],
      ["Admin.Mod.Escalate", "escalate", "danger"],
      ["Admin.Mod.IssueWarning", "warn", "ghost"],
      ["Admin.Mod.IssueStrike", "strike", "danger"],
      ["Admin.Mod.SuspendUser", "suspend", "danger"],
      ["Admin.Mod.BanUser", "ban", "danger"]
    ];
    if (report.targetType !== "Team") buttons.push(["Admin.Mod.DeleteMessage", "deletemessage", "danger"]);
    if (report.teamId) {
      buttons.push(["Admin.Team.Lock", "lockteam", "ghost"]);
      buttons.push(["Admin.Mod.DeleteTeam", "deleteteam", "danger"]);
    }
    buttons.forEach(([labelKey, action, tone]) => {
      const button = UI.el("button", { class: "admin-btn " + tone + " sm", type: "button", text: T(labelKey) });
      button.addEventListener("click", () => moderationAction(report.reportId, action));
      actions.appendChild(button);
    });
    body.appendChild(UI.el("div", { class: "admin-detail-section" }, [UI.el("h3", { text: T("Admin.Reports.Actions") }), actions]));

    UI.modal({ title: T("Admin.Audience.ReportLabel", report.reportId), size: "lg", body: body });
  }

  const ACTION_KEYS = {
    underreview: "Admin.Mod.UnderReview",
    resolve: "Admin.Mod.Resolve",
    dismiss: "Admin.Mod.Dismiss",
    escalate: "Admin.Mod.Escalate",
    warn: "Admin.Mod.IssueWarning",
    strike: "Admin.Mod.IssueStrike",
    suspend: "Admin.Mod.SuspendUser",
    ban: "Admin.Mod.BanUser",
    deletemessage: "Admin.Mod.DeleteMessage",
    lockteam: "Admin.Team.Lock",
    deleteteam: "Admin.Mod.DeleteTeam"
  };

  function moderationAction(reportId, action) {
    const needsViolation = action === "warn" || action === "strike";
    const form = formNode([
      field(T("Admin.Common.Reason"), UI.el("textarea", { name: "reason", placeholder: T("Admin.Reports.ReasonPlaceholder") }))
    ]);
    let violation = null;
    if (needsViolation) {
      violation = UI.el("select", { name: "violationType" }, [
        "Harassment", "Spam", "HateSpeech", "InappropriateContent", "Impersonation", "Cheating", "Other"
      ].map((value) => UI.el("option", { value: value, text: statusLabel(value) })));
      form.insertBefore(field(T("Admin.Reports.ViolationType"), violation), form.firstChild);
    }
    UI.modal({
      title: T("Admin.Reports.ConfirmAction", T(ACTION_KEYS[action] || action)),
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Admin.Reports.ApplyAction"),
          className: action === "dismiss" || action === "underreview" ? "btn-primary" : "btn-danger",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast(T("Admin.User.ReasonRequired"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/moderation/reports/" + reportId + "/action", {
                action: action,
                reason: reason,
                violationType: violation ? violation.value : null,
                isStrike: action === "strike"
              });
              UI.toast(T("Admin.Report.ActionApplied"), "success");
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
    if (!items.length) { emptyRow(body, 9, T("Admin.Reports.NoWarnings")); return; }
    items.forEach((warning) => {
      const row = UI.el("tr");
      row.appendChild(textCell("#" + warning.warningNumber));
      row.appendChild(cell(warning.userName, warning.userEmail));
      row.appendChild(textCell(statusLabel(warning.violationType)));
      const type = UI.el("td");
      type.appendChild(tag(warning.isStrike ? T("Admin.Common.Strike") : T("Admin.Common.Warning"), warning.isStrike ? "danger" : "warn"));
      row.appendChild(type);
      row.appendChild(textCell(warning.reason));
      row.appendChild(textCell(warning.issuedBy));
      row.appendChild(textCell(fmtDateTime(warning.issuedAt)));
      const status = UI.el("td");
      status.appendChild(tag(statusLabel(warning.status), statusTone(warning.status)));
      row.appendChild(status);
      const action = UI.el("td");
      if (warning.status === "Active") {
        const button = UI.el("button", { class: "admin-btn ghost sm", type: "button", text: T("Common.Cancel") });
        button.addEventListener("click", () => cancelWarning(warning));
        action.appendChild(button);
      }
      row.appendChild(action);
      body.appendChild(row);
    });
  }

  function cancelWarning(warning) {
    const form = formNode([field(T("Admin.Common.Reason"), UI.el("textarea", { name: "reason", placeholder: T("Admin.Report.CancelReasonPlaceholder") }))]);
    UI.modal({
      title: T("Admin.Report.CancelWarning", warning.warningNumber),
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Admin.Report.CancelWarningAction"),
          className: "btn-danger",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast(T("Admin.User.ReasonRequired"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/moderation/warnings/" + warning.userWarningId + "/cancel", { reason: reason });
              UI.toast(T("Admin.Report.WarningCancelled"), "success");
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
    if (!items.length) { emptyRow(body, 8, T("Admin.Reports.NoRestrictions")); return; }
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
      row.appendChild(textCell(restriction.expiresAt ? fmtDateTime(restriction.expiresAt) : T("Admin.Restrictions.Indefinite")));
      const stateCell = UI.el("td");
      stateCell.appendChild(tag(restriction.isActive ? T("Admin.Common.Active") : T("Admin.Common.Expired"), restriction.isActive ? "success" : "neutral"));
      row.appendChild(stateCell);
      body.appendChild(row);
    });
  }

  async function loadAppeals() {
    const items = await Api.get("/admin/moderation/appeals" + query({ status: $("#appeal-status").value }));
    const body = $("#appeals-body");
    UI.clear(body);
    if (!items.length) { emptyRow(body, 7, T("Admin.Reports.NoAppeals")); return; }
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
        const button = UI.el("button", { class: "admin-btn ghost sm", type: "button", text: T("Admin.Reports.Decide") });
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
      field(T("Admin.Appeals.Decision"), UI.el("select", { name: "decision" }, [
        UI.el("option", { value: "Approved", text: T("Admin.Appeals.Approve") }),
        UI.el("option", { value: "Rejected", text: T("Admin.Appeals.Reject") })
      ])),
      field(T("Admin.Common.Reason"), UI.el("textarea", { name: "reason", placeholder: T("Admin.Appeals.ReasonPlaceholder") }))
    ]);
    UI.modal({
      title: T("Admin.Audience.AppealFrom", appeal.userName),
      body: form,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Admin.Appeals.Submit"),
          className: "btn-primary",
          onClick: async ({ close, button }) => {
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast(T("Admin.User.ReasonRequired"), "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/moderation/appeals/" + appeal.moderationAppealId + "/decision", {
                decision: form.querySelector('[name="decision"]').value,
                reason: reason
              });
              UI.toast(T("Admin.Report.AppealDecided"), "success");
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
    drawChart("#chart-registrations", "line", data.registrationsTrend, { color: "#6D28D9", label: T("Admin.Chart.Registrations") });
    drawChart("#chart-activity", "line", data.activityTrend, { color: "#F7B955", fill: "rgba(247,185,85,.14)", label: T("Admin.Analytics.Activity") });
    drawChart("#chart-features", "bar", data.featureUsage.map((item) => ({ label: item.feature, value: item.count })), {
      horizontal: true, color: "#5B21B6", fill: "rgba(91,33,182,.55)", label: T("Admin.Analytics.Usage")
    });
    drawChart("#chart-countries", "bar", audience.countries.map((item) => ({ label: item.country, value: item.visitors })), {
      horizontal: true, color: "#4ADE9A", fill: "rgba(74,222,154,.55)", label: T("Admin.Chart.Visitors")
    });
    drawChart("#chart-devices", "bar", audience.deviceDistribution, {
      horizontal: true, color: "#F7B955", fill: "rgba(247,185,85,.55)", label: T("Admin.Analytics.Visits")
    });
    drawChart("#chart-browsers", "bar", audience.browserDistribution, {
      horizontal: true, color: "#6D28D9", fill: "rgba(109,40,217,.55)", label: T("Admin.Analytics.Visits")
    });
    const visitBody = $("#analytics-recent-visits");
    if (visitBody) {
      UI.clear(visitBody);
      if (!audience.recentVisits.length) {
        visitBody.appendChild(UI.el("tr", {}, UI.el("td", { class: "admin-empty-cell", colspan: "4", text: T("Admin.Reports.NoVisits") })));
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
    $("#analytics-note").textContent = data.geographicNote || audience.note || T("Admin.Reports.NoAudienceData");
    if (state.userAnalytics) renderUserAnalytics(state.userAnalytics);
    if (state.teamAnalytics) renderTeamAnalytics(state.teamAnalytics);
  }

  async function loadUserAnalytics() {
    const id = $("#analytics-user-id").value.trim();
    if (!id) { UI.toast(T("Admin.Audience.EnterUserId"), "error"); return; }
    const from = $("#analytics-from").value;
    const to = $("#analytics-to").value;
    state.userAnalytics = await Api.get("/admin/analytics/users/" + encodeURIComponent(id) + query({ from: from, to: to }));
    renderUserAnalytics(state.userAnalytics);
  }

  function renderUserAnalytics(data) {
    const panel = $("#user-analytics-panel");
    panel.hidden = false;
    UI.clear(panel);
    panel.appendChild(UI.el("h4", { text: T("Admin.Analytics.UserPanel", data.fullName) }));
    const grid = UI.el("div", { class: "admin-mini-grid" });
    [
      [T("Admin.Analytics.Study"), fmtHours(data.totalStudyHours)],
      [T("Admin.Analytics.Daily"), data.dailyStudyMinutes + "m"],
      [T("Admin.Analytics.Weekly"), data.weeklyStudyMinutes + "m"],
      [T("Admin.Analytics.Monthly"), data.monthlyStudyMinutes + "m"],
      [T("Admin.Analytics.Completion"), fmtPct(data.completionRate)],
      [T("Admin.Common.Teams"), fmtNum(data.teamsJoined)]
    ].forEach(([label, value]) => grid.appendChild(UI.el("div", {}, [UI.el("span", { text: label }), UI.el("strong", { text: value })])));
    panel.appendChild(grid);
    const canvas = UI.el("canvas", { id: "chart-user-study" });
    const box = UI.el("div", { class: "admin-chart" }, canvas);
    panel.appendChild(box);
    drawChart("#chart-user-study", "line", data.studyTrend, { color: "#4ADE9A", fill: "rgba(74,222,154,.13)", label: T("Admin.Analytics.StudyMinutes") });
    const taskCanvas = UI.el("canvas", { id: "chart-user-tasks" });
    const taskBox = UI.el("div", { class: "admin-donut-wrap", style: "margin:12px auto 0;width:150px;height:150px" }, taskCanvas);
    panel.appendChild(taskBox);
    drawDonut("#chart-user-tasks", [
      { label: T("Admin.Analytics.Completed"), value: data.completedTasks || 0, color: "#4ADE9A" },
      { label: T("Admin.Common.Pending"), value: data.pendingTasks || 0, color: "#F7B955" }
    ]);
  }

  async function loadTeamAnalytics() {
    const id = $("#analytics-team-id").value.trim();
    if (!id) { UI.toast(T("Admin.Audience.EnterTeamId"), "error"); return; }
    const from = $("#analytics-from").value;
    const to = $("#analytics-to").value;
    state.teamAnalytics = await Api.get("/admin/analytics/teams/" + encodeURIComponent(id) + query({ from: from, to: to }));
    renderTeamAnalytics(state.teamAnalytics);
  }

  function renderTeamAnalytics(data) {
    const panel = $("#team-analytics-panel");
    panel.hidden = false;
    UI.clear(panel);
    panel.appendChild(UI.el("h4", { text: T("Admin.Analytics.TeamPanel", data.teamName) }));
    const grid = UI.el("div", { class: "admin-mini-grid" });
    [
      [T("Admin.Analytics.Study"), fmtHours(data.totalStudyHours)],
      [T("Admin.Common.Members"), fmtNum(data.activeMembers) + " / " + fmtNum(data.totalMembers)],
      [T("Admin.Analytics.Tasks"), fmtNum(data.completedTeamTasks)],
      [T("Admin.Analytics.Completion"), fmtPct(data.taskCompletionRate)],
      [T("Admin.Common.Messages"), fmtNum(data.messagesSent)],
      [T("Admin.Analytics.Growth7d"), fmtNum(data.growthPerWeek)]
    ].forEach(([label, value]) => grid.appendChild(UI.el("div", {}, [UI.el("span", { text: label }), UI.el("strong", { text: value })])));
    panel.appendChild(grid);
    const canvas = UI.el("canvas", { id: "chart-team-activity" });
    const box = UI.el("div", { class: "admin-chart" }, canvas);
    panel.appendChild(box);
    drawChart("#chart-team-activity", "line", data.activityTrend, { color: "#F7B955", fill: "rgba(247,185,85,.14)", label: T("Admin.Analytics.Activity") });
  }

  // -------------------------------------------------------------------------
  // Performance
  // -------------------------------------------------------------------------
  async function loadPerformance(silent) {
    const data = await Api.get("/admin/performance");
    if (!silent) {
      $("#perf-uptime").textContent = data.uptimeHours.toFixed(2) + "h";
      $("#perf-started").textContent = T("Admin.Perf.Since", fmtDateTime(data.startedAt));
      $("#perf-rpm").textContent = data.requestsPerMinute.toFixed(2);
      $("#perf-total").textContent = T("Admin.Perf.RequestsCount", fmtNum(data.totalRequests));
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
      health.innerHTML = "<i></i>" + (data.healthHealthy ? T("Admin.Perf.Healthy") : T("Admin.Perf.Degraded"));
      $("#perf-health-text").textContent = data.healthStatus;
      drawChart("#chart-requests", "line", data.requestsTrend, { color: "#5CC8FF", fill: "rgba(92,200,255,.12)", label: T("Admin.Perf.RequestsLabel") });
      renderEndpointRows($("#perf-slow"), data.slowestEndpoints);
      renderEndpointRows($("#perf-hot"), data.mostCalledEndpoints);
      renderMetrics($("#perf-db"), data.databaseMetrics);
      renderMetrics($("#perf-infra"), data.infrastructureMetrics);
      renderPerformanceGauges(data);
      renderPerformanceChecks(data.recentChecks || []);
    }
    return data;
  }

  function renderPerformanceGauges(data) {
    const successRate = Math.max(0, Math.min(100, Math.round((100 - (data.errorRate || 0)) * 10) / 10));
    const dbScore = data.healthHealthy ? Math.max(10, Math.min(100, Math.round(100 - (data.dbLatencyMs || 0) / 5))) : 0;
    const apiScore = Math.max(0, Math.min(100, Math.round(100 - (data.p50Ms || 0) / 20 - (data.errorRate || 0) * 3)));
    const overall = Math.round((successRate + dbScore + apiScore) / 3);
    const badge = $("#perf-score-badge");
    if (badge) {
      badge.textContent = T("Admin.Perf.ScoreBadge", overall);
      badge.className = "admin-badge-pill " + (overall >= 85 ? "ok" : overall >= 60 ? "warn" : "danger");
    }
    renderApex("#apex-perf-gauges", {
      chart: { type: "radialBar", height: 215, background: "transparent", fontFamily: "inherit" },
      theme: { mode: "dark" },
      series: [overall, successRate, dbScore],
      labels: [T("Admin.Perf.Overall"), T("Admin.Perf.SuccessRate"), T("Admin.Perf.DbSpeed")],
      colors: ["#4ADE9A", "#6D28D9", "#5CC8FF"],
      plotOptions: {
        radialBar: {
          track: { background: "rgba(255,255,255,0.06)" },
          dataLabels: {
            name: { fontSize: "11px", color: isLightMode() ? "#6B6480" : "#B8AACF" },
            value: { fontSize: "15px", color: isLightMode() ? "#1D1430" : "#F7F3FF", fontWeight: 700, formatter: (v) => Math.round(v) + "%" },
            total: { show: true, label: T("Admin.Perf.Health"), color: isLightMode() ? "#6B6480" : "#B8AACF", formatter: () => overall + "/100" }
          }
        }
      },
      legend: { show: true, position: "bottom", labels: { colors: "#E9E2F8" } }
    });
  }

  function renderPerformanceChecks(checks) {
    const body = $("#perf-checks-body");
    if (!body) return;
    body.replaceChildren();
    if (!checks.length) {
      emptyRow(body, 6, T("Admin.Perf.NoChecks"));
      return;
    }
    checks.forEach((c) => {
      const tone = c.score >= 85 ? "ok" : c.score >= 60 ? "warn" : "bad";
      const pill = UI.el("span", { class: "admin-score-pill " + tone }, [UI.el("i"), UI.el("span", { text: String(c.score) })]);
      const row = UI.el("tr");
      row.appendChild(UI.el("td", {}, pill));
      row.appendChild(textCell(c.mode));
      row.appendChild(textCell(fmtMs(c.dbLatencyMs)));
      row.appendChild(textCell(fmtMs(c.apiP95Ms)));
      row.appendChild(textCell(fmtPct(c.errorRate)));
      row.appendChild(textCell(fmtDateTime(c.checkedAtUtc)));
      body.appendChild(row);
    });
  }

  function renderEndpointRows(body, items) {
    if (!body) return;
    body.replaceChildren();
    if (!items || !items.length) { emptyRow(body, 6, T("Admin.Perf.NoTraffic")); return; }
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
      UI.el("strong", { text: health.healthy ? T("Admin.Health.Operational") : T("Admin.Perf.Degraded") }),
      UI.el("p", { text: health.data.database === "reachable" ? T("Admin.Health.Responding") : T("Admin.Health.DependenciesDown") })
    ]));

    const details = $("#health-details");
    UI.clear(details);
    [
      [T("Admin.Health.Status"), health.data.status || T("Admin.Common.Unknown")],
      [T("Admin.Health.Application"), statusLabel(health.data.application || "unknown")],
      [T("Admin.Health.Database"), statusLabel(health.data.database || "unknown")],
      [T("Admin.Health.Checked"), fmtDateTime(health.data.checkedAtUtc) || T("Admin.Common.JustNow")],
      [T("Admin.Health.Detail"), health.data.detail || T("Admin.Health.NoIssues")]
    ].forEach(([label, value]) => details.appendChild(UI.el("div", {}, [UI.el("span", { text: label }), UI.el("strong", { text: value })])));

    const services = $("#health-services");
    const serviceRows = [
      [T("Admin.Health.AdminApi"), T("Admin.Health.Operational"), T("Admin.Health.Authenticated")],
      [T("Admin.Health.RequestMetrics"), T("Admin.Health.Operational"), T("Admin.Health.InProcess")],
      [T("Admin.Health.AuditTrail"), T("Admin.Health.Operational"), T("Admin.Health.Persistent")],
      [T("Admin.Health.ModerationEngine"), T("Admin.Health.Operational"), T("Admin.Health.AutomatedEscalation")],
      [T("Admin.Health.CdnCharts"), T("Admin.Health.Optional"), "jsDelivr"],
      [T("Admin.Health.Geolocation"), T("Admin.Health.Operational"), "ipwho.is + cache"]
    ];
    UI.clear(services);
    serviceRows.forEach(([name, status, detail]) => {
      const row = UI.el("div", { class: "admin-service" });
      const dot = UI.el("span", { class: "dot" });
      if (status !== T("Admin.Health.Operational")) dot.style.background = status === T("Admin.Health.Unavailable") ? "#FF6B6B" : "#F7B955";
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
    const teamCreateBtn = $("#team-create");
    if (teamCreateBtn) teamCreateBtn.addEventListener("click", openCreateTeam);
    const perfRunBtn = $("#perf-run-check");
    if (perfRunBtn) {
      perfRunBtn.addEventListener("click", async () => {
        const selected = document.querySelector('input[name="perf-mode"]:checked');
        const mode = selected ? selected.value : "desktop";
        perfRunBtn.disabled = true;
        try {
          const check = await Api.post("/admin/performance/check?mode=" + encodeURIComponent(mode), {});
          UI.toast(T("Admin.Perf.ProbeDone", check.score, check.dbLatencyMs), "success");
          await loadPerformance();
        } catch (error) {
          UI.toast(error.message, "error");
        } finally {
          perfRunBtn.disabled = false;
        }
      });
    }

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

    const settingsForm = $("#settings-form");
    if (settingsForm) settingsForm.addEventListener("submit", saveSettingsForm);
    const themeToggle = $("#admin-theme-toggle");
    if (themeToggle) {
      themeToggle.addEventListener("click", () => {
        persistAdminTheme(document.body.classList.contains("admin-light") ? "dark" : "light");
      });
    }
    $$("#admin-swatch-row .admin-swatch").forEach((btn) => {
      btn.addEventListener("click", () => applyAdminAccent(btn.dataset.accent || "purple"));
    });
    const langToggle = $("#admin-lang-toggle");
    if (langToggle && window.FocusFlowI18n) {
      langToggle.addEventListener("click", () => {
        const current = (localStorage.getItem("ff_lang") === "ar") ? "ar" : "en";
        applyAdminLanguage(current === "ar" ? "en" : "ar");
        if (state.section === "overview") loadOverview().catch(() => {});
        else if (state.section === "analytics") loadAnalytics().catch(() => {});
        else if (state.section === "performance") loadPerformance().catch(() => {});
      });
    }
    $$("#admin-lang-seg [data-lang]").forEach((btn) => {
      btn.addEventListener("click", () => applyAdminLanguage(btn.dataset.lang));
    });
    $$("#admin-theme-seg [data-theme]").forEach((btn) => {
      btn.addEventListener("click", () => persistAdminTheme(btn.dataset.theme));
    });
    window.addEventListener("ff:langchange", syncAdminPreferences);

    window.addEventListener("hashchange", () => {
      const section = location.hash.replace("#", "");
      if (titles[section] && section !== state.section) setSection(section, false);
    });
  }

  // Only the brand hue changes per accent. Surfaces, borders and radii always come
  // from tokens.css so the admin console and the app share one set of neutrals.
  const ACCENTS = {
    amber: {
      dark:  { bg: "#171321", bg2: "#171321", s1: "#211A2D", s2: "#30263D", s3: "#30263D", br: "#3A304A", bs: "#3A304A", p: "#E59F28", p2: "#F7B955", ps: "rgba(247,185,85,.20)", ac: "#FCD98A", g1: "rgba(247,185,85,.32)", g2: "rgba(245,158,11,.12)" },
      light: { bg: "#F6F4FB", bg2: "#FFFFFF", s1: "#FFFFFF", s2: "#F2EDF9", s3: "#EFE8FD", br: "#E9E4F4", bs: "#F2EDF9", p: "#D97706", p2: "#F59E0B", ps: "rgba(217,119,6,.13)", ac: "#B45309", g1: "rgba(245,185,80,.26)", g2: "rgba(217,119,6,.12)" }
    },
    slate: {
      dark:  { bg: "#171321", bg2: "#171321", s1: "#211A2D", s2: "#30263D", s3: "#30263D", br: "#3A304A", bs: "#3A304A", p: "#0EA5E9", p2: "#5CC8FF", ps: "rgba(56,189,248,.18)", ac: "#7DD3FC", g1: "rgba(56,189,248,.30)", g2: "rgba(14,165,233,.12)" },
      light: { bg: "#F6F4FB", bg2: "#FFFFFF", s1: "#FFFFFF", s2: "#F2EDF9", s3: "#EFE8FD", br: "#E9E4F4", bs: "#F2EDF9", p: "#0284C7", p2: "#0EA5E9", ps: "rgba(2,132,199,.12)", ac: "#0369A1", g1: "rgba(245,205,130,.20)", g2: "rgba(14,165,233,.14)" }
    },
    mint: {
      dark:  { bg: "#171321", bg2: "#171321", s1: "#211A2D", s2: "#30263D", s3: "#30263D", br: "#3A304A", bs: "#3A304A", p: "#16A34A", p2: "#4ADE9A", ps: "rgba(74,222,154,.18)", ac: "#86EFAC", g1: "rgba(74,222,154,.30)", g2: "rgba(34,197,94,.12)" },
      light: { bg: "#F6F4FB", bg2: "#FFFFFF", s1: "#FFFFFF", s2: "#F2EDF9", s3: "#EFE8FD", br: "#E9E4F4", bs: "#F2EDF9", p: "#15803D", p2: "#22C55E", ps: "rgba(21,128,61,.12)", ac: "#166534", g1: "rgba(245,205,130,.20)", g2: "rgba(34,197,94,.14)" }
    }
  };

  const PALETTE_PROPS = ["--a-bg","--a-bg-2","--a-surface","--a-surface-2","--a-surface-3","--a-border",
    "--a-border-soft","--a-primary","--a-primary-2","--a-primary-soft","--a-accent","--a-bg-glow","--a-bg-glow-2"];

  function applyPalette(name, mode) {
    const s = document.body.style;
    if (!name || name === "purple" || !ACCENTS[name]) {
      // Default accent: clear the inline overrides so tokens.css/aubergine.css drive the palette.
      PALETTE_PROPS.forEach((k) => s.removeProperty(k));
      return;
    }
    const t = ACCENTS[name][mode === "light" ? "light" : "dark"];
    s.setProperty("--a-bg", t.bg);
    s.setProperty("--a-bg-2", t.bg2);
    s.setProperty("--a-surface", t.s1);
    s.setProperty("--a-surface-2", t.s2);
    s.setProperty("--a-surface-3", t.s3);
    s.setProperty("--a-border", t.br);
    s.setProperty("--a-border-soft", t.bs);
    s.setProperty("--a-primary", t.p);
    s.setProperty("--a-primary-2", t.p2);
    s.setProperty("--a-primary-soft", t.ps);
    s.setProperty("--a-accent", t.ac);
    s.setProperty("--a-bg-glow", t.g1);
    s.setProperty("--a-bg-glow-2", t.g2);
  }

  function applyAdminAccent(name) {
    const mode = document.body.classList.contains("admin-light") ? "light" : "dark";
    applyPalette(name, mode);
    $$("#admin-swatch-row .admin-swatch").forEach((s) => s.classList.toggle("active", s.dataset.accent === name));
    try { localStorage.setItem("ff_admin_accent", name); } catch {}
  }

  function applyAdminLanguage(lang) {
    const safe = lang === "ar" ? "ar" : "en";
    try { localStorage.setItem("ff_lang", safe); } catch {}
    // The admin console is rendered server-side from the ff_lang cookie, so switching
    // in place would leave every @L string in the old language. Persist, then reload.
    if (window.FocusFlowI18n) window.FocusFlowI18n.applyLang(safe);
    location.reload();
  }

  function syncAdminPreferences() {
    let theme = "dark";
    let lang = "en";
    try {
      theme = localStorage.getItem("ff_admin_theme") === "dark" ? "dark" : "light";
      lang = localStorage.getItem("ff_lang") === "ar" ? "ar" : "en";
    } catch {}
    $$("#admin-theme-seg [data-theme]").forEach((btn) => {
      const active = btn.dataset.theme === theme;
      btn.classList.toggle("active", active);
      btn.setAttribute("aria-pressed", String(active));
    });
    $$("#admin-lang-seg [data-lang]").forEach((btn) => {
      const active = btn.dataset.lang === lang;
      btn.classList.toggle("active", active);
      btn.setAttribute("aria-pressed", String(active));
    });
  }

  function applyAdminTheme(theme) {
    const isLight = String(theme || "").toLowerCase() === "light";
    document.body.classList.toggle("admin-light", isLight);
    try { localStorage.setItem("ff_admin_theme", isLight ? "light" : "dark"); } catch {}
    let accent = "purple";
    try { accent = localStorage.getItem("ff_admin_accent") || "purple"; } catch {}
    applyPalette(accent, isLight ? "light" : "dark");
    const btn = $("#admin-theme-label");
    if (btn) btn.textContent = isLight ? T("Admin.Common.Dark") : T("Admin.Common.Light");
    const icon = $("#admin-theme-icon");
    if (icon) {
      icon.innerHTML = isLight
        ? '<path d="M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z"/>'
        : '<circle cx="12" cy="12" r="5"/><path d="M12 1v2M12 21v2M4.22 4.22l1.42 1.42M18.36 18.36l1.42 1.42M1 12h2M21 12h2M4.22 19.78l1.42-1.42M18.36 5.64l1.42-1.42"/>';
    }
    const badge = $("#set-theme-badge");
    if (badge) badge.textContent = isLight ? T("Admin.Common.Light") : T("Admin.Common.Dark");
    const label = $("#set-theme-label");
    if (label) label.textContent = isLight ? T("Admin.Settings.ThemeLightName") : T("Admin.Settings.ThemeDarkName");
    syncAdminPreferences();
  }

  async function persistAdminTheme(theme) {
    const nextTheme = theme === "light" ? "light" : "dark";
    applyAdminTheme(nextTheme);
    if ($("#set-admin-theme")) $("#set-admin-theme").value = nextTheme;
    try {
      const current = await Api.get("/admin/settings");
      await Api.put("/admin/settings", {
        adminTheme: nextTheme,
        weekStartsOn: current.weekStartsOn,
        maxUploadMb: current.maxUploadMb,
        defaultFocusMinutes: current.defaultFocusMinutes,
        defaultBreakMinutes: current.defaultBreakMinutes,
        defaultLongBreakMinutes: current.defaultLongBreakMinutes,
        warningBanThreshold: current.warningBanThreshold,
        allowPublicRegistration: current.allowPublicRegistration,
        maintenanceMode: current.maintenanceMode,
        reason: "Changed admin console theme"
      });
      UI.toast(T("Admin.Settings.ThemeSwitched", nextTheme), "success");
      if (state.section === "performance") loadPerformance().catch(() => {});
      else if (state.section === "overview") loadOverview().catch(() => {});
      else if (state.section === "analytics") loadAnalytics().catch(() => {});
    } catch (error) {
      UI.toast(error.message, "error");
    }
  }

  async function loadSettings() {
    const data = await Api.get("/admin/settings");
    applyAdminTheme(data.adminTheme);
    if ($("#set-admin-theme")) $("#set-admin-theme").value = data.adminTheme || "dark";
    if ($("#set-week-starts")) $("#set-week-starts").value = data.weekStartsOn || "Saturday";
    if ($("#set-max-upload")) $("#set-max-upload").value = data.maxUploadMb ?? 20;
    if ($("#set-focus-min")) $("#set-focus-min").value = data.defaultFocusMinutes ?? 25;
    if ($("#set-break-min")) $("#set-break-min").value = data.defaultBreakMinutes ?? 5;
    if ($("#set-long-min")) $("#set-long-min").value = data.defaultLongBreakMinutes ?? 15;
    if ($("#set-ban-threshold")) $("#set-ban-threshold").value = data.warningBanThreshold ?? 3;
    if ($("#set-allow-reg")) $("#set-allow-reg").checked = Boolean(data.allowPublicRegistration);
    if ($("#set-maint-mode")) $("#set-maint-mode").checked = Boolean(data.maintenanceMode);
    if ($("#set-updated-at")) $("#set-updated-at").textContent = fmtDateTime(data.updatedAt);
    return data;
  }

  async function saveSettingsForm(event) {
    event.preventDefault();
    const btn = $("#settings-save");
    if (btn) btn.disabled = true;
    try {
      const payload = {
        adminTheme: $("#set-admin-theme").value,
        weekStartsOn: $("#set-week-starts").value,
        maxUploadMb: Number($("#set-max-upload").value),
        defaultFocusMinutes: Number($("#set-focus-min").value),
        defaultBreakMinutes: Number($("#set-break-min").value),
        defaultLongBreakMinutes: Number($("#set-long-min").value),
        warningBanThreshold: Number($("#set-ban-threshold").value),
        allowPublicRegistration: $("#set-allow-reg").checked,
        maintenanceMode: $("#set-maint-mode").checked,
        reason: ($("#set-reason").value || "").trim() || null
      };
      const updated = await Api.put("/admin/settings", payload);
      applyAdminTheme(updated.adminTheme);
      if ($("#set-reason")) $("#set-reason").value = "";
      if ($("#set-updated-at")) $("#set-updated-at").textContent = fmtDateTime(updated.updatedAt);
      UI.toast(T("Admin.Settings.Saved"), "success");
      loadAudit().catch(() => {});
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      if (btn) btn.disabled = false;
    }
  }

  async function init() {
    try {
      applyAdminTheme(localStorage.getItem("ff_admin_theme") || "light");
      applyAdminAccent(localStorage.getItem("ff_admin_accent") || "purple");
      syncAdminPreferences();
    } catch {}
    wire();
    try {
      const user = await Api.get("/auth/me", { allowUnauthorized: true });
      Api.setUser(user);
      if (!user || user.role !== "Admin") {
        location.replace("/dashboard");
        return;
      }
      state.admin = user;
      setAdminIdentity(user);
    } catch (error) {
      location.replace("/login?next=" + encodeURIComponent("/admin"));
      return;
    }

    const requested = location.hash.replace("#", "");
    loadSettings().catch(() => {});
    setSection(titles[requested] ? requested : "overview", false);
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", init);
  } else {
    init();
  }
})();
