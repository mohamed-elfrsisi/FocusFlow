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
    Chart.defaults.color = isLightMode() ? "#4A4336" : "#9292AC";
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
    const labels = hasData ? segments.map((s) => s.label) : ["No data"];
    const values = hasData ? segments.map((s) => s.value) : [1];
    const colors = hasData ? segments.map((s) => s.color) : ["rgba(255,255,255,0.08)"];

    state.charts[id] = new Chart(canvas.getContext("2d"), {
      type: "doughnut",
      data: {
        labels: labels,
        datasets: [{
          data: values,
          backgroundColor: colors,
          borderColor: getComputedStyle(document.body).getPropertyValue("--a-surface").trim() || (isLightMode() ? "#FFFDF8" : "#12121F"),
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
            backgroundColor: "#1A1A2C",
            borderColor: "#2B2B44",
            borderWidth: 1,
            titleColor: "#F3F3FA",
            bodyColor: "#C9C9DC",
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
      users: fmtNum(overview.activeUsers) + " active · " + fmtNum(overview.suspendedUsers) + " suspended",
      reports: fmtNum(overview.escalatedReports) + " escalated · " + fmtNum(overview.pendingAppeals) + " appeals",
      tasks: fmtNum(overview.totalTasks || 0) + " tasks (" + fmtNum(overview.pendingTasks || 0) + " open · " + fmtNum(overview.totalTasksCompleted || 0) + " done)",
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

    renderOverviewHealth(overview);
    renderOverviewAnalytics(overview, globalRes, audienceRes, perfRes);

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
      { label: "Active members", value: regularActive, color: "#4ADE9A" },
      { label: "Admins", value: ov.adminUsers || 0, color: "#8B7CFF" },
      { label: "Suspended", value: ov.suspendedUsers || 0, color: "#F7B955" },
      { label: "Banned", value: ov.bannedUsers || 0, color: "#FF6B6B" }
    ];
    drawDonut("#chart-overview-users", userSegments);
    const totalUsers = Math.max(0, ov.totalUsers || 0);
    const activePct = totalUsers > 0 ? Math.round(((ov.activeUsers || 0) / totalUsers) * 1000) / 10 : 0;
    const usersCenter = $("#ov-users-center");
    if (usersCenter) usersCenter.textContent = fmtNum(totalUsers);
    const usersSub = $("#ov-users-center-sub");
    if (usersSub) usersSub.textContent = activePct + "% active";
    const usersBadge = $("#ov-users-badge");
    if (usersBadge) {
      usersBadge.textContent = "+" + fmtNum(ov.newUsersLast30Days || 0) + " new (30d)";
      usersBadge.className = "admin-badge-pill " + (activePct >= 80 ? "ok" : "warn");
    }
    renderBreakdown($("#ov-users-breakdown"), userSegments, totalUsers);
    renderKpiTiles($("#ov-users-tiles"), [
      { label: "Active", value: ov.activeUsers || 0, tone: "ok" },
      { label: "Suspended", value: ov.suspendedUsers || 0, tone: "warn" },
      { label: "Banned", value: ov.bannedUsers || 0, tone: "danger" }
    ]);
    const usersBar = $("#ov-users-bar");
    if (usersBar) usersBar.style.width = Math.min(100, activePct) + "%";
    const usersBarLabel = $("#ov-users-bar-label");
    if (usersBarLabel) usersBarLabel.textContent = fmtNum(ov.activeUsers || 0) + " of " + fmtNum(totalUsers) + " (" + activePct + "%)";

    const safetySegments = [
      { label: "Active teams", value: ov.activeTeams || 0, color: "#4ADE9A" },
      { label: "Live sessions", value: ov.activeSessions || 0, color: "#5CC8FF" },
      { label: "Pending reports", value: ov.pendingReports || 0, color: "#F7B955" },
      { label: "Locked teams", value: ov.lockedTeams || 0, color: "#FF6B6B" }
    ];
    drawDonut("#chart-overview-safety", safetySegments);
    const totalTeams = Math.max(0, ov.totalTeams || 0);
    const healthyTeamsPct = totalTeams > 0 ? Math.round(((ov.activeTeams || 0) / totalTeams) * 1000) / 10 : 100;
    const safetyCenter = $("#ov-safety-center");
    if (safetyCenter) safetyCenter.textContent = fmtNum(totalTeams);
    const safetySub = $("#ov-safety-center-sub");
    if (safetySub) safetySub.textContent = fmtNum(ov.activeSessions || 0) + " live";
    const safetyBadge = $("#ov-safety-badge");
    if (safetyBadge) {
      const queueLoad = (ov.pendingReports || 0) + (ov.pendingAppeals || 0);
      safetyBadge.textContent = queueLoad === 0 ? "Queue clear" : fmtNum(queueLoad) + " in queue";
      safetyBadge.className = "admin-badge-pill " + (queueLoad === 0 ? "ok" : "warn");
    }
    const safetyTotal = safetySegments.reduce((a, s) => a + s.value, 0);
    renderBreakdown($("#ov-safety-breakdown"), safetySegments, safetyTotal);
    renderKpiTiles($("#ov-safety-tiles"), [
      { label: "Active teams", value: ov.activeTeams || 0, tone: "ok" },
      { label: "Warnings", value: ov.activeWarnings || 0, tone: "warn" },
      { label: "Locked", value: ov.lockedTeams || 0, tone: "danger" }
    ]);
    const safetyBar = $("#ov-safety-bar");
    if (safetyBar) safetyBar.style.width = Math.min(100, healthyTeamsPct) + "%";
    const safetyBarLabel = $("#ov-safety-bar-label");
    if (safetyBarLabel) safetyBarLabel.textContent = totalTeams > 0 ? fmtNum(ov.activeTeams || 0) + " of " + fmtNum(totalTeams) + " (" + healthyTeamsPct + "%)" : "No teams created yet";

    const insightsBox = $("#overview-insights");
    if (insightsBox) {
      UI.clear(insightsBox);
      const tasksPerUser = totalUsers > 0 ? (Math.round(((ov.totalTasksCompleted || 0) / totalUsers) * 10) / 10) : 0;
      const insights = [
        {
          color: "#4ADE9A",
          title: "Community activation: " + activePct + "%",
          body: fmtNum(ov.activeUsers || 0) + " active accounts with " + fmtNum(ov.newUsersLast30Days || 0) + " new signups in the last 30 days."
        },
        {
          color: (ov.pendingReports || 0) > 0 ? "#F7B955" : "#5CC8FF",
          title: (ov.pendingReports || 0) > 0 ? fmtNum(ov.pendingReports) + " reports awaiting review" : "Trust & safety queue is clear",
          body: fmtNum(ov.activeWarnings || 0) + " active warnings, " + fmtNum(ov.escalatedReports || 0) + " escalated, and " + fmtNum(ov.pendingAppeals || 0) + " pending appeals."
        },
        {
          color: "#8B7CFF",
          title: fmtHours(ov.totalStudyHours || 0) + " logged across platform",
          body: fmtNum(ov.totalTasks || 0) + " tasks (" + fmtNum(ov.pendingTasks || 0) + " open, " + fmtNum(ov.totalTasksCompleted || 0) + " done · " + tasksPerUser + " done/user) and " + fmtNum(ov.totalMessages || 0) + " team messages."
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
      host.appendChild(UI.el("div", { class: "admin-empty", text: "Chart library loading or offline." }));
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
    if (options.chart) options.chart.foreColor = light ? "#4E4538" : "#9292AC";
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
        colors: ["#7C3085", "#ECB22E"],
        series: [
          { name: "Registrations", data: trendLabels.map((l) => regMap.get(l) || 0) },
          { name: "Platform activity", data: trendLabels.map((l) => actMap.get(l) || 0) }
        ],
        dataLabels: { enabled: false },
        stroke: { curve: "smooth", width: 2.5 },
        fill: { type: "solid", opacity: 0.16 },
        grid: { borderColor: "rgba(255,255,255,0.06)", strokeDashArray: 4 },
        xaxis: { categories: trendLabels, labels: { style: { colors: "#9292AC", fontSize: "11px" }, rotate: 0 }, axisBorder: { show: false }, axisTicks: { show: false } },
        yaxis: { labels: { style: { colors: "#9292AC", fontSize: "11px" }, formatter: (v) => Math.round(v) } },
        legend: { position: "top", horizontalAlign: "right", labels: { colors: "#C9C9DC" } },
        tooltip: { theme: "dark" }
      });
    } else {
      const host = $("#apex-overview-trend");
      if (host) { UI.clear(host); host.appendChild(UI.el("div", { class: "admin-empty", text: "No trend samples yet." })); }
    }

    const countries = (audienceData && audienceData.countries ? audienceData.countries : []).slice(0, 10);
    if (countries.length) {
      renderApex("#apex-overview-countries", {
        chart: { type: "bar", height: 270, toolbar: { show: false }, background: "transparent", fontFamily: "inherit" },
        theme: { mode: "dark" },
        plotOptions: { bar: { horizontal: true, borderRadius: 6, barHeight: "62%", distributed: true } },
        colors: ["#4ADE9A", "#5CC8FF", "#8B7CFF", "#F7B955", "#6C63FF", "#34D399", "#38BDF8", "#A78BFA", "#FBBF24", "#FB7185"],
        series: [{ name: "Visitors", data: countries.map((c) => c.visitors) }],
        dataLabels: { enabled: true, style: { colors: ["#F3F3FA"], fontSize: "11px" }, formatter: (val) => fmtNum(val) },
        grid: { borderColor: "rgba(255,255,255,0.06)", xaxis: { lines: { show: true } }, yaxis: { lines: { show: false } } },
        xaxis: { categories: countries.map((c) => (c.countryCode && c.countryCode !== "??" ? c.countryCode + " · " : "") + c.country), labels: { style: { colors: "#9292AC", fontSize: "11px" } } },
        yaxis: { labels: { style: { colors: "#E2E2F0", fontSize: "11.5px" } } },
        legend: { show: false },
        tooltip: { theme: "dark" }
      });
    } else {
      const host = $("#apex-overview-countries");
      if (host) { UI.clear(host); host.appendChild(UI.el("div", { class: "admin-empty", text: "No country visits recorded yet. Browse pages to populate GeoIP stats." })); }
    }

    const features = (globalData && globalData.featureUsage) || [];
    if (features.length) {
      renderApex("#apex-overview-features", {
        chart: { type: "bar", height: 270, toolbar: { show: false }, background: "transparent", fontFamily: "inherit" },
        theme: { mode: "dark" },
        plotOptions: { bar: { borderRadius: 7, columnWidth: "48%", distributed: true } },
        colors: ["#6C63FF", "#4ADE9A", "#5CC8FF", "#F7B955", "#8B7CFF", "#FB7185"],
        series: [{ name: "Actions", data: features.map((f) => f.count) }],
        dataLabels: { enabled: true, style: { colors: ["#F3F3FA"], fontSize: "11px" } },
        grid: { borderColor: "rgba(255,255,255,0.06)", strokeDashArray: 4 },
        xaxis: { categories: features.map((f) => f.feature), labels: { style: { colors: "#9292AC", fontSize: "11px" } }, axisBorder: { show: false } },
        yaxis: { labels: { style: { colors: "#9292AC", fontSize: "11px" }, formatter: (v) => Math.round(v) } },
        legend: { show: false },
        tooltip: { theme: "dark" }
      });
    } else {
      const host = $("#apex-overview-features");
      if (host) { UI.clear(host); host.appendChild(UI.el("div", { class: "admin-empty", text: "No feature usage data yet." })); }
    }

    renderOverviewFlowchart(ov);
    renderOverviewPeakHours(globalData);
    renderOverviewRuntimeStrip(perfData);
  }

  function renderOverviewPeakHours(globalData) {
    const peakHours = (globalData && globalData.peakHours) || [];
    const peakBadge = $("#ov-peak-badge");
    if (peakBadge) {
      peakBadge.textContent = (globalData && globalData.peakHourSummary) || "No hourly traffic yet";
    }
    if (peakHours.length) {
      const maxVal = Math.max(...peakHours.map((p) => p.value || 0));
      renderApex("#apex-overview-peakhours", {
        chart: { type: "bar", height: 240, toolbar: { show: false }, background: "transparent", fontFamily: "inherit" },
        theme: { mode: "dark" },
        plotOptions: { bar: { borderRadius: 4, columnWidth: "60%", distributed: true } },
        colors: peakHours.map((p) => (p.value === maxVal && maxVal > 0 ? "#F7B955" : "#6C63FF")),
        series: [{ name: "Events", data: peakHours.map((p) => p.value) }],
        dataLabels: { enabled: false },
        grid: { borderColor: "rgba(255,255,255,0.06)", strokeDashArray: 4 },
        xaxis: { categories: peakHours.map((p) => p.label.slice(0, 2)), labels: { style: { colors: "#9292AC", fontSize: "10.5px" } }, axisBorder: { show: false } },
        yaxis: { labels: { style: { colors: "#9292AC", fontSize: "11px" }, formatter: (v) => Math.round(v) } },
        legend: { show: false },
        tooltip: {
          theme: "dark",
          x: { formatter: (val) => val + ":00 UTC" },
          y: { formatter: (val) => fmtNum(val) + " events" }
        }
      });
    } else {
      const host = $("#apex-overview-peakhours");
      if (host) { UI.clear(host); host.appendChild(UI.el("div", { class: "admin-empty", text: "No hourly traffic recorded yet." })); }
    }
  }

  function renderOverviewRuntimeStrip(perf) {
    if (!perf) return;
    const dbEl = $("#ov-db-latency");
    if (dbEl) dbEl.textContent = perf.healthHealthy ? fmtMs(perf.dbLatencyMs || 0) : "Unreachable";
    const rpmEl = $("#ov-rpm");
    if (rpmEl) rpmEl.textContent = (perf.requestsPerMinute || 0).toFixed(2);
    const p95Sub = $("#ov-p95-sub");
    if (p95Sub) p95Sub.textContent = "P95 " + fmtMs(perf.p95Ms || 0) + " · " + fmtPct(perf.errorRate || 0) + " err";
    const memEl = $("#ov-mem");
    if (memEl) memEl.textContent = fmtBytes(perf.processMemoryBytes || 0);
    const upSub = $("#ov-uptime-sub");
    if (upSub) upSub.textContent = "Uptime " + (perf.uptimeHours || 0).toFixed(2) + "h · " + fmtNum(perf.threadCount || 0) + " threads";
  }

  async function renderOverviewFlowchart(ov) {
    const host = $("#overview-flowchart");
    if (!host) return;
    if (typeof mermaid === "undefined") {
      host.textContent = "Flowchart library offline.";
      return;
    }
    try {
      mermaid.initialize({
        startOnLoad: false,
        theme: isLightMode() ? "default" : "dark",
        themeVariables: isLightMode()
          ? { primaryColor: "#F3EDE0", primaryTextColor: "#1D1913", primaryBorderColor: "#5B5BD6", lineColor: "#5B5BD6", fontSize: "12px" }
          : {
              primaryColor: "#1E1E31",
              primaryTextColor: "#F3F3FA",
              primaryBorderColor: "#6C63FF",
              lineColor: "#8B7CFF",
              secondaryColor: "#171727",
              tertiaryColor: "#12121F",
              fontSize: "12px"
            },
        flowchart: { curve: "basis", htmlLabels: false }
      });
      const graph = [
        "flowchart LR",
        "  A[\"Users (" + fmtNum(ov.totalUsers || 0) + ")\"] --> B[\"Teams (" + fmtNum(ov.totalTeams || 0) + ")\"]",
        "  A --> C[\"Focus Sessions (" + fmtNum(ov.activeSessions || 0) + " live)\"]",
        "  B --> C",
        "  C --> D[\"Tasks (" + fmtNum(ov.totalTasks || 0) + " total · " + fmtNum(ov.totalTasksCompleted || 0) + " done)\"]",
        "  B --> E[\"Chat (" + fmtNum(ov.totalMessages || 0) + ")\"]",
        "  E --> F[\"Reports (" + fmtNum(ov.pendingReports || 0) + ")\"]",
        "  F --> G[\"Warnings (" + fmtNum(ov.activeWarnings || 0) + ")\"]"
      ].join("\n");
      const id = "ff-flow-" + Date.now();
      const result = await mermaid.render(id, graph);
      host.innerHTML = result.svg;
    } catch {
      host.textContent = "Could not render flowchart.";
    }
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
    actions.appendChild(teamAction("Edit team", () => openEditTeam(team)));
    actions.appendChild(teamAction("Add member", () => openAddTeamMember(team)));
    if (team.isLocked) actions.appendChild(teamAction("Unlock team", () => lockTeam(team, false)));
    else actions.appendChild(teamAction("Lock team", () => lockTeam(team, true)));
    actions.appendChild(teamAction("Transfer ownership", () => transferTeam(team)));
    if ((team.members || []).some((m) => m.role !== "Owner")) {
      actions.appendChild(teamAction("Remove member", () => openRemoveTeamMember(team)));
    }
    actions.appendChild(teamAction("Delete team", () => deleteTeam(team), "danger"));
    body.appendChild(UI.el("div", { class: "admin-detail-section" }, [UI.el("h3", { text: "Actions" }), actions]));

    UI.modal({ title: "Team · " + team.teamName, size: "lg", body: body });

    function teamAction(label, handler, tone) {
      const button = UI.el("button", { class: "admin-btn " + (tone === "danger" ? "danger" : "ghost") + " sm", type: "button", text: label });
      button.addEventListener("click", handler);
      return button;
    }
  }

  function openCreateTeam() {
    const form = formNode([
      field("Team name", UI.el("input", { type: "text", name: "teamName", placeholder: "Study squad", required: "required" })),
      field("Owner user ID", UI.el("input", { type: "text", name: "ownerUserId", placeholder: "Paste active user ID", required: "required" })),
      field("Study mode", UI.el("select", { name: "studyMode" }, [
        UI.el("option", { value: "Pomodoro", text: "Pomodoro" }),
        UI.el("option", { value: "Normal", text: "Normal" })
      ])),
      field("Access mode", UI.el("select", { name: "accessMode" }, [
        UI.el("option", { value: "Closed", text: "Closed" }),
        UI.el("option", { value: "Open", text: "Open" })
      ]))
    ]);
    UI.modal({
      title: "Create team",
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Create team",
          className: "btn-primary",
          onClick: async ({ close, button }) => {
            const teamName = form.querySelector('[name="teamName"]').value.trim();
            const ownerUserId = form.querySelector('[name="ownerUserId"]').value.trim();
            const studyMode = form.querySelector('[name="studyMode"]').value;
            const accessMode = form.querySelector('[name="accessMode"]').value;
            if (teamName.length < 3 || !ownerUserId) { UI.toast("Enter team name (3+ chars) and owner user ID.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/teams", { teamName, ownerUserId, studyMode, accessMode });
              UI.toast("Team created.", "success");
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
      field("Team name", UI.el("input", { type: "text", name: "teamName", value: team.teamName || "" })),
      field("Study mode", UI.el("select", { name: "studyMode" }, [
        UI.el("option", { value: "Pomodoro", text: "Pomodoro", selected: team.studyMode === "Pomodoro" ? "selected" : null }),
        UI.el("option", { value: "Normal", text: "Normal", selected: team.studyMode === "Normal" ? "selected" : null })
      ])),
      field("Access mode", UI.el("select", { name: "accessMode" }, [
        UI.el("option", { value: "Closed", text: "Closed", selected: team.accessMode === "Closed" ? "selected" : null }),
        UI.el("option", { value: "Open", text: "Open", selected: team.accessMode === "Open" ? "selected" : null })
      ])),
      field("Reason", UI.el("textarea", { name: "reason", placeholder: "Reason for updating team settings" }))
    ]);
    UI.modal({
      title: "Edit " + team.teamName,
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Save changes",
          className: "btn-primary",
          onClick: async ({ close, button }) => {
            const teamName = form.querySelector('[name="teamName"]').value.trim();
            const studyMode = form.querySelector('[name="studyMode"]').value;
            const accessMode = form.querySelector('[name="accessMode"]').value;
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (teamName.length < 3 || reason.length < 3) { UI.toast("Team name and reason are required.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.put("/admin/teams/" + team.teamId, { teamName, studyMode, accessMode, reason });
              UI.toast("Team updated.", "success");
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
      field("User ID", UI.el("input", { type: "text", name: "userId", placeholder: "Paste active user ID" })),
      field("Reason", UI.el("textarea", { name: "reason", placeholder: "Why is this user being added?" }))
    ]);
    UI.modal({
      title: "Add member to " + team.teamName,
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Add member",
          className: "btn-primary",
          onClick: async ({ close, button }) => {
            const userId = form.querySelector('[name="userId"]').value.trim();
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (!userId || reason.length < 3) { UI.toast("User ID and reason are required.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.post("/admin/teams/" + team.teamId + "/members", { userId, reason });
              UI.toast("Member added.", "success");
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
      field("Member", UI.el("select", { name: "userId" }, options)),
      field("Reason", UI.el("textarea", { name: "reason", placeholder: "Reason for removing this member" }))
    ]);
    UI.modal({
      title: "Remove member from " + team.teamName,
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Remove member",
          className: "btn-danger",
          onClick: async ({ close, button }) => {
            const userId = form.querySelector('[name="userId"]').value;
            const reason = form.querySelector('[name="reason"]').value.trim();
            if (reason.length < 3) { UI.toast("Please provide a reason.", "error"); return false; }
            button.disabled = true;
            try {
              await Api.del("/admin/teams/" + team.teamId + "/members/" + encodeURIComponent(userId) + "?reason=" + encodeURIComponent(reason));
              UI.toast("Member removed.", "success");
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
    const taskCanvas = UI.el("canvas", { id: "chart-user-tasks" });
    const taskBox = UI.el("div", { class: "admin-donut-wrap", style: "margin:12px auto 0;width:150px;height:150px" }, taskCanvas);
    panel.appendChild(taskBox);
    drawDonut("#chart-user-tasks", [
      { label: "Completed", value: data.completedTasks || 0, color: "#4ADE9A" },
      { label: "Pending", value: data.pendingTasks || 0, color: "#F7B955" }
    ]);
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
      badge.textContent = "Score " + overall + "/100";
      badge.className = "admin-badge-pill " + (overall >= 85 ? "ok" : overall >= 60 ? "warn" : "danger");
    }
    renderApex("#apex-perf-gauges", {
      chart: { type: "radialBar", height: 215, background: "transparent", fontFamily: "inherit" },
      theme: { mode: "dark" },
      series: [overall, successRate, dbScore],
      labels: ["Overall", "Success %", "DB Speed"],
      colors: ["#4ADE9A", "#8B7CFF", "#5CC8FF"],
      plotOptions: {
        radialBar: {
          track: { background: "rgba(255,255,255,0.06)" },
          dataLabels: {
            name: { fontSize: "11px", color: isLightMode() ? "#4E4538" : "#9292AC" },
            value: { fontSize: "15px", color: isLightMode() ? "#1D1913" : "#F3F3FA", fontWeight: 700, formatter: (v) => Math.round(v) + "%" },
            total: { show: true, label: "Health", color: isLightMode() ? "#4E4538" : "#9292AC", formatter: () => overall + "/100" }
          }
        }
      },
      legend: { show: true, position: "bottom", labels: { colors: "#C9C9DC" } }
    });
  }

  function renderPerformanceChecks(checks) {
    const body = $("#perf-checks-body");
    if (!body) return;
    body.replaceChildren();
    if (!checks.length) {
      emptyRow(body, 6, "Click “Analyze now” to run your first probe.");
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
          UI.toast("Probe completed: score " + check.score + "/100 (" + check.dbLatencyMs + " ms DB)", "success");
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

  const ACCENTS = {
    purple: {
      dark:  { bg: "#1A1D21", bg2: "#141619", s1: "#222529", s2: "#2A2D32", s3: "#30343A", br: "#383B40", bs: "#2E3237", p: "#611F69", p2: "#7C3085", ps: "rgba(124,48,133,.20)", ac: "#ECB22E", g1: "rgba(97,31,105,.35)", g2: "rgba(124,48,133,.14)" },
      light: { bg: "#F8F4EC", bg2: "#FFFDF8", s1: "#FFFDF8", s2: "#F3EDE0", s3: "#EBE2D0", br: "#E6DEC9", bs: "#EFE8D8", p: "#611F69", p2: "#4A154B", ps: "rgba(97,31,105,.12)", ac: "#D69E1B", g1: "rgba(97,31,105,.14)", g2: "rgba(236,178,46,.12)" }
    },
    amber: {
      dark:  { bg: "#0F0B07", bg2: "#140F0A", s1: "#1B140E", s2: "#221911", s3: "#2B2016", br: "#3B2C1D", bs: "#2F2317", p: "#E59F28", p2: "#F7B955", ps: "rgba(247,185,85,.20)", ac: "#FCD98A", g1: "rgba(247,185,85,.32)", g2: "rgba(245,158,11,.12)" },
      light: { bg: "#FAF4E8", bg2: "#FFFDF7", s1: "#FFFDF7", s2: "#F5EBDA", s3: "#ECE0C8", br: "#E6D6B8", bs: "#EFE3CC", p: "#D97706", p2: "#F59E0B", ps: "rgba(217,119,6,.13)", ac: "#B45309", g1: "rgba(245,185,80,.26)", g2: "rgba(217,119,6,.12)" }
    },
    slate: {
      dark:  { bg: "#060B14", bg2: "#0A111E", s1: "#0E1726", s2: "#131F33", s3: "#192840", br: "#223654", bs: "#1B2B44", p: "#0EA5E9", p2: "#5CC8FF", ps: "rgba(56,189,248,.18)", ac: "#7DD3FC", g1: "rgba(56,189,248,.30)", g2: "rgba(14,165,233,.12)" },
      light: { bg: "#F6F5EE", bg2: "#FDFCF8", s1: "#FDFCF8", s2: "#ECEFE9", s3: "#E1E7E0", br: "#D7DFD8", bs: "#E5EAE5", p: "#0284C7", p2: "#0EA5E9", ps: "rgba(2,132,199,.12)", ac: "#0369A1", g1: "rgba(245,205,130,.20)", g2: "rgba(14,165,233,.14)" }
    },
    mint: {
      dark:  { bg: "#06100C", bg2: "#091611", s1: "#0D1D16", s2: "#12261D", s3: "#183126", br: "#204233", bs: "#1A3529", p: "#16A34A", p2: "#4ADE9A", ps: "rgba(74,222,154,.18)", ac: "#86EFAC", g1: "rgba(74,222,154,.30)", g2: "rgba(34,197,94,.12)" },
      light: { bg: "#F6F6ED", bg2: "#FCFDF8", s1: "#FCFDF8", s2: "#EBF1E5", s3: "#DFEAD6", br: "#D2E0C8", bs: "#E3ECE0", p: "#15803D", p2: "#22C55E", ps: "rgba(21,128,61,.12)", ac: "#166534", g1: "rgba(245,205,130,.20)", g2: "rgba(34,197,94,.14)" }
    }
  };

  function applyPalette(name, mode) {
    const t = (ACCENTS[name] || ACCENTS.purple)[mode === "light" ? "light" : "dark"];
    const s = document.body.style;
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
    if (window.FocusFlowI18n) window.FocusFlowI18n.applyLang(safe);
    syncAdminPreferences();
  }

  function syncAdminPreferences() {
    let theme = "dark";
    let lang = "en";
    try {
      theme = localStorage.getItem("ff_admin_theme") === "light" ? "light" : "dark";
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
    if (btn) btn.textContent = isLight ? "Dark" : "Light";
    const icon = $("#admin-theme-icon");
    if (icon) {
      icon.innerHTML = isLight
        ? '<path d="M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z"/>'
        : '<circle cx="12" cy="12" r="5"/><path d="M12 1v2M12 21v2M4.22 4.22l1.42 1.42M18.36 18.36l1.42 1.42M1 12h2M21 12h2M4.22 19.78l1.42-1.42M18.36 5.64l1.42-1.42"/>';
    }
    const badge = $("#set-theme-badge");
    if (badge) badge.textContent = isLight ? "Light" : "Dark";
    const label = $("#set-theme-label");
    if (label) label.textContent = isLight ? "FocusFlow (light)" : "Obsidian (dark)";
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
      UI.toast("Theme switched to " + nextTheme + " mode.", "success");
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
      UI.toast("Platform settings saved & applied.", "success");
      loadAudit().catch(() => {});
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      if (btn) btn.disabled = false;
    }
  }

  async function init() {
    try {
      applyAdminTheme(localStorage.getItem("ff_admin_theme") || "dark");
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
    checkHealth();
    loadSettings().catch(() => {});
    setSection(titles[requested] ? requested : "overview", false);
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", init);
  } else {
    init();
  }
})();
