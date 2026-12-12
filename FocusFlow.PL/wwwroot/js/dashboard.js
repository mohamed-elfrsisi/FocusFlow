/* Dashboard: one parallel load, every card degrades on its own, and new users get a guided start. */
(function () {
  "use strict";

  const $ = (id) => document.getElementById(id);
  const DAY = 86400000;
  const PRIORITY_ORDER = { high: 0, medium: 1, low: 2 };

  const user = Api.getUser() || {};
  const firstName = String(user.fullName || user.name || "").split(" ")[0];
  let weekChart = null;
  let data = null;
  let aiState = null;
  let aiWired = false;

  /* ---------------------------------------------------------------- helpers */
  const ymd = (date) => UI.dateInputValue(date);
  const addDays = (date, n) => new Date(date.getFullYear(), date.getMonth(), date.getDate() + n);
  // The API stores UTC; a timestamp without a zone suffix is still UTC, so mark it before converting to the local day.
  const dayFromDate = (iso) => {
    const text = String(iso);
    return ymd(new Date(/[zZ]$|[+-]\d{2}:?\d{2}$/.test(text) ? text : text + "Z"));
  };
  const plural = (n, one, many) => n + " " + (n === 1 ? one : many || one + "s");
  const settled = (result, fallback) => (result && result.status === "fulfilled" && result.value != null ? result.value : fallback);

  const t = (text) => (window.FocusFlowI18n ? window.FocusFlowI18n.t(text) : text);

  function greetingWord() {
    const hour = new Date().getHours();
    return hour < 5 ? t("Working late") : hour < 12 ? t("Good morning") : hour < 18 ? t("Good afternoon") : t("Good evening");
  }

  function greetingText() {
    if (!firstName) return greetingWord();
    const sep = window.FocusFlowI18n && window.FocusFlowI18n.getLang() === "ar" ? "، " : ", ";
    return greetingWord() + sep + firstName;
  }

  function pct(done, target) {
    return target ? Math.min(100, Math.round((done / target) * 100)) : 0;
  }

  function dueLabel(task, today) {
    if (task.dueDate < today) {
      const days = Math.max(1, Math.round((new Date(today + "T00:00:00") - new Date(task.dueDate + "T00:00:00")) / DAY));
      return { text: "Overdue " + days + "d", tone: "late" };
    }
    if (task.dueDate === today) return { text: "Today", tone: "today" };
    if (task.dueDate === ymd(addDays(new Date(), 1))) return { text: "Tomorrow", tone: "soon" };
    return { text: UI.formatDate(task.dueDate), tone: "later" };
  }

  /* --------------------------------------------------------------- analysis */
  function analyse(open, done, dashboard) {
    const today = UI.todayDate();
    const byDay = new Map();
    done.forEach((task) => {
      if (!task.completedAt) return;
      const key = dayFromDate(task.completedAt);
      byDay.set(key, (byDay.get(key) || 0) + 1);
    });

    let cursor = new Date();
    if (!byDay.get(ymd(cursor))) cursor = addDays(cursor, -1);
    let streak = 0;
    while (byDay.get(ymd(cursor))) { streak += 1; cursor = addDays(cursor, -1); }

    let best = 0;
    let run = 0;
    for (let i = 83; i >= 0; i -= 1) {
      if (byDay.get(ymd(addDays(new Date(), -i)))) { run += 1; best = Math.max(best, run); } else run = 0;
    }

    const sumDays = (from, to) => {
      let total = 0;
      for (let i = from; i <= to; i += 1) total += byDay.get(ymd(addDays(new Date(), -i))) || 0;
      return total;
    };
    const last7 = sumDays(0, 6);
    const prev7 = sumDays(7, 13);

    const from = ymd(addDays(new Date(), -13));
    const windowDue = open.filter((t) => t.dueDate >= from && t.dueDate <= today).length
      + done.filter((t) => t.dueDate >= from && t.dueDate <= today).length;
    const windowDone = done.filter((t) => t.dueDate >= from && t.dueDate <= today).length;

    const weekdayTotals = [0, 0, 0, 0, 0, 0, 0];
    let total84 = 0;
    let active84 = 0;
    for (let i = 0; i < 84; i += 1) {
      const date = addDays(new Date(), -i);
      const count = byDay.get(ymd(date)) || 0;
      weekdayTotals[date.getDay()] += count;
      total84 += count;
      if (count) active84 += 1;
    }
    const bestWeekday = weekdayTotals.indexOf(Math.max(...weekdayTotals));

    const overdue = open.filter((t) => t.dueDate < today);
    const dueToday = open.filter((t) => t.dueDate === today);
    const mix = { High: 0, Medium: 0, Low: 0 };
    open.forEach((t) => { mix[t.priority] = (mix[t.priority] || 0) + 1; });

    return {
      today, byDay, streak, best, last7, prev7, overdue, dueToday, mix,
      doneToday: byDay.get(today) || 0,
      hitRate: windowDue ? Math.round((windowDone / windowDue) * 100) : null,
      windowDue, total84, active84,
      bestWeekday: total84 ? bestWeekday : null,
      hasAnyTask: open.length + done.length > 0,
      goals: dashboard ? dashboard.goals : { daily: { target: 0, done: 0 }, weekly: { target: 0, done: 0 } }
    };
  }

  /* ------------------------------------------------------------------ cards */
  function renderHeader(s, open) {
    $("greeting").textContent = greetingText();
    $("today-label").textContent = new Date().toLocaleDateString(undefined, { weekday: "long", month: "long", day: "numeric" });
    let line;
    if (!s.hasAnyTask) line = "Add your first task to get your day moving.";
    else if (s.overdue.length) line = plural(s.overdue.length, "task") + " overdue and " + s.dueToday.length + " due today. Start with the oldest one.";
    else if (s.dueToday.length) line = plural(s.dueToday.length, "task") + " left today" + (s.doneToday ? " · " + s.doneToday + " already done." : ".");
    else if (open.length) line = "Nothing due today. " + plural(open.length, "task") + " planned ahead.";
    else line = "You are all caught up. Enjoy it, or plan something small.";
    $("dx-summary").textContent = line;
  }

  function kpi(label, value, sub, tone, bar, importance) {
    const size = importance ? " pri-" + importance : "";
    return UI.el("article", { class: "dx-kpi" + size + (tone ? " " + tone : "") }, [
      UI.el("span", { class: "dx-kpi-label", text: label }),
      UI.el("strong", { class: "dx-kpi-value", text: value }),
      UI.el("small", { class: "dx-kpi-sub", text: sub }),
      bar === undefined ? null : UI.el("div", { class: "dx-kpi-bar" }, UI.el("span", { style: "width:" + bar + "%" }))
    ]);
  }

  function renderKpis(s, open) {
    const host = $("dx-kpis");
    UI.clear(host);
    const daily = s.goals.daily;
    const weekly = s.goals.weekly;
    const trend = s.last7 - s.prev7;
    host.appendChild(kpi("Today", daily.target ? daily.done + " / " + daily.target : String(s.doneToday),
      daily.target ? "Daily goal · " + pct(daily.done, daily.target) + "%" : "Set a daily goal", "", daily.target ? pct(daily.done, daily.target) : undefined, 1));
    host.appendChild(kpi("Open tasks", String(open.length), s.dueToday.length ? plural(s.dueToday.length, "task") + " due today" : "Nothing due today", "", undefined, 2));
    host.appendChild(kpi("Overdue", String(s.overdue.length), s.overdue.length ? "Needs your attention" : "All caught up", s.overdue.length ? "danger" : "good", undefined, s.overdue.length ? 1 : 3));
    host.appendChild(kpi("Day streak", String(s.streak), s.best > s.streak ? "Best: " + plural(s.best, "day") : s.streak ? "Personal best" : "Finish a task today", s.streak ? "good" : "", undefined, s.streak ? 2 : 3));
    host.appendChild(kpi("This week", weekly.target ? weekly.done + " / " + weekly.target : String(s.last7),
      trend === 0 ? "Same as the 7 days before" : (trend > 0 ? "+" : "") + trend + " vs the 7 days before", "", weekly.target ? pct(weekly.done, weekly.target) : undefined, 2));
    host.appendChild(kpi("On-time rate", s.hitRate === null ? "—" : s.hitRate + "%", s.hitRate === null ? "No tasks were due in 14 days" : "of tasks due in 14 days", s.hitRate !== null && s.hitRate < 50 ? "danger" : "", undefined, 3));
  }

  function taskRow(task, s) {
    const box = UI.el("input", { class: "task-check", type: "checkbox", "aria-label": "Mark " + task.title + " done" });
    box.addEventListener("change", async () => {
      box.disabled = true;
      try { await Api.patch("/tasks/" + task.taskId + "/done", { isDone: true }); await load(); }
      catch (error) { box.checked = false; box.disabled = false; UI.toast(error.message, "error"); }
    });
    const due = dueLabel(task, s.today);
    return UI.el("div", { class: "dx-row" }, [
      box,
      UI.el("div", { class: "dx-row-main" }, [UI.el("strong", { class: "dx-row-title", text: task.title })]),
      UI.priorityChip(task.priority),
      UI.el("span", { class: "dx-due " + due.tone, text: due.text })
    ]);
  }

  function renderUpNext(s, open) {
    const host = $("dx-upnext");
    UI.clear(host);
    if (!open.length) {
      host.appendChild(UI.emptyState("✓", s.hasAnyTask ? "Everything is done" : "No tasks yet", s.hasAnyTask ? "Add something small to keep the streak alive." : "Type a task above, or open the task board to plan your week."));
      return;
    }
    const sorted = open.slice().sort((a, b) =>
      (a.dueDate < s.today ? 0 : 1) - (b.dueDate < s.today ? 0 : 1) ||
      a.dueDate.localeCompare(b.dueDate) ||
      (PRIORITY_ORDER[String(a.priority).toLowerCase()] ?? 1) - (PRIORITY_ORDER[String(b.priority).toLowerCase()] ?? 1));
    sorted.slice(0, 7).forEach((task) => host.appendChild(taskRow(task, s)));
    if (sorted.length > 7) host.appendChild(UI.el("a", { class: "dx-more", href: "/tasks", text: "View all " + sorted.length + " open tasks →" }));
  }

  function ring(label, done, target) {
    const value = pct(done, target);
    const ns = "http://www.w3.org/2000/svg";
    const mk = (cls) => { const c = document.createElementNS(ns, "circle"); c.setAttribute("class", cls); c.setAttribute("cx", "32"); c.setAttribute("cy", "32"); c.setAttribute("r", "27"); c.setAttribute("pathLength", "100"); return c; };
    const svg = document.createElementNS(ns, "svg");
    svg.setAttribute("viewBox", "0 0 64 64");
    svg.setAttribute("aria-hidden", "true");
    svg.appendChild(mk("dx-ring-track"));
    const bar = mk("dx-ring-bar");
    bar.setAttribute("stroke-dasharray", value + " 100");
    svg.appendChild(bar);
    return UI.el("div", { class: "dx-ring" }, [
      UI.el("div", { class: "dx-ring-art" }, [svg, UI.el("span", { text: target ? value + "%" : "—" })]),
      UI.el("div", null, [UI.el("strong", { text: label }), UI.el("small", { text: target ? done + " of " + target + " tasks" : "No goal set" })])
    ]);
  }

  function themeColors() {
    const style = getComputedStyle(document.body);
    return {
      text: style.getPropertyValue("--c-text-muted").trim() || "#9292AC",
      grid: style.getPropertyValue("--c-border").trim() || "#383B40",
      bar: style.getPropertyValue("--c-primary-dark").trim() || "#7C3085",
      today: "#ECB22E"
    };
  }

  function renderWeek(points, s) {
    const rings = $("dx-rings");
    UI.clear(rings);
    rings.appendChild(ring("Daily goal", s.goals.daily.done, s.goals.daily.target));
    rings.appendChild(ring("Weekly goal", s.goals.weekly.done, s.goals.weekly.target));

    const canvas = $("week-chart");
    const labels = points.map((p) => new Date(p.date + "T00:00:00").toLocaleDateString(undefined, { weekday: "short" }));
    const values = points.map((p) => p.count);
    $("week-chart-empty").hidden = values.some((v) => v > 0);
    if (weekChart) { weekChart.destroy(); weekChart = null; }
    if (typeof Chart === "undefined") {
      canvas.hidden = true;
      const wrap = canvas.parentElement;
      wrap.querySelectorAll(".dx-fallback").forEach((n) => n.remove());
      const max = Math.max(1, ...values);
      wrap.appendChild(UI.el("div", { class: "dx-fallback" }, values.map((v, i) => UI.el("div", { class: "dx-fallback-col" }, [
        UI.el("i", { style: "height:" + Math.max(4, (v / max) * 110) + "px" }), UI.el("small", { text: labels[i] })]))));
      return;
    }
    canvas.hidden = false;
    const c = themeColors();
    const todayIndex = points.findIndex((p) => p.date === s.today);
    weekChart = new Chart(canvas, {
      type: "bar",
      data: { labels, datasets: [{ data: values, backgroundColor: values.map((_, i) => (i === todayIndex ? c.today : c.bar)), borderRadius: 6, maxBarThickness: 34 }] },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: { legend: { display: false }, tooltip: { displayColors: false, callbacks: { label: (ctx) => ctx.parsed.y + " finished" } } },
        scales: {
          x: { grid: { display: false }, border: { display: false }, ticks: { color: c.text } },
          y: { beginAtZero: true, ticks: { precision: 0, color: c.text }, grid: { color: c.grid }, border: { display: false } }
        }
      }
    });
  }

  function renderHeatmap(s) {
    const host = $("dx-heatmap");
    UI.clear(host);
    const days = [];
    for (let i = 83; i >= 0; i -= 1) days.push(addDays(new Date(), -i));
    const max = Math.max(1, ...days.map((d) => s.byDay.get(ymd(d)) || 0));
    const level = (n) => (!n ? 0 : Math.min(4, Math.ceil((n / max) * 4)));
    for (let pad = 0; pad < days[0].getDay(); pad += 1) host.appendChild(UI.el("i", { class: "pad" }));
    days.forEach((date) => {
      const count = s.byDay.get(ymd(date)) || 0;
      host.appendChild(UI.el("i", { class: "l" + level(count) + (ymd(date) === s.today ? " today" : ""), title: plural(count, "task") + " · " + date.toLocaleDateString(undefined, { weekday: "short", month: "short", day: "numeric" }) }));
    });
  }

  function renderInsights(s) {
    const host = $("dx-insights");
    UI.clear(host);
    const names = ["Sundays", "Mondays", "Tuesdays", "Wednesdays", "Thursdays", "Fridays", "Saturdays"];
    const items = [
      ["Finished (12 wks)", String(s.total84)],
      ["Active days", s.active84 + " of 84"],
      ["Avg per active day", s.active84 ? (s.total84 / s.active84).toFixed(1) + " tasks" : "—"],
      ["Best weekday", s.bestWeekday === null ? "—" : names[s.bestWeekday]],
      ["Longest streak", plural(s.best, "day")]
    ];
    items.forEach(([label, value]) => host.appendChild(UI.el("div", { class: "dx-insight" }, [UI.el("small", { text: label }), UI.el("strong", { text: value })])));
  }

  function renderMix(s, open) {
    const host = $("dx-mix");
    UI.clear(host);
    $("dx-mix-sub").textContent = open.length ? plural(open.length, "open task") : "Nothing open right now";
    const max = Math.max(1, s.mix.High, s.mix.Medium, s.mix.Low);
    ["High", "Medium", "Low"].forEach((name) => {
      host.appendChild(UI.el("div", { class: "dx-mix-row" }, [
        UI.el("span", { text: name }),
        UI.el("div", { class: "dx-mix-track" }, UI.el("i", { class: name.toLowerCase(), style: "width:" + (s.mix[name] ? Math.max(4, (s.mix[name] / max) * 100) : 0) + "%" })),
        UI.el("strong", { text: String(s.mix[name] || 0) })
      ]));
    });
  }

  function renderNextSteps(s, openTasks) {
    const host = $("dx-next-steps");
    if (!host) return;
    UI.clear(host);
    const steps = [];
    if (s.overdue.length) {
      steps.push({ tone: "danger", title: "Clear your oldest overdue task", detail: s.overdue[0].title });
    }
    if (s.dueToday.length) {
      steps.push({ tone: "today", title: "Finish what is due today", detail: s.dueToday[0].title });
    }
    if (s.goals.daily.target && s.goals.daily.done < s.goals.daily.target) {
      const left = s.goals.daily.target - s.goals.daily.done;
      steps.push({ tone: "", title: "Finish " + plural(left, "task") + " to hit today's goal", detail: "Daily goal " + s.goals.daily.done + " of " + s.goals.daily.target });
    }
    if (!steps.length && openTasks.length) {
      steps.push({ tone: "", title: "Pick one task and start a focus block", detail: openTasks[0].title });
    }
    if (!steps.length) {
      steps.push({ tone: "good", title: "You are all caught up", detail: "Add a small task or enjoy a well-earned break." });
    }

    host.appendChild(UI.el("p", { class: "dx-next-title", text: "Do this next" }));
    steps.slice(0, 3).forEach((step, index) => {
      host.appendChild(UI.el("div", { class: "dx-step" + (step.tone ? " " + step.tone : "") }, [
        UI.el("span", { class: "dx-step-num", "aria-hidden": "true", text: String(index + 1) }),
        UI.el("div", { class: "dx-step-main" }, [
          UI.el("strong", { text: step.title }),
          UI.el("small", { text: step.detail })
        ])
      ]));
    });
    const primary = s.overdue.length || s.dueToday.length || openTasks.length
      ? UI.el("a", { class: "btn btn-sm btn-primary", href: "/focus", text: "Start focus" })
      : UI.el("a", { class: "btn btn-sm", href: "/tasks", text: "Plan a task" });
    host.appendChild(primary);
  }

  function renderAiCard(s, openTasks, teamCount, friendCount) {
    aiState = {
      facts: {
        dailyTarget: s.goals.daily.target,
        dailyDone: s.goals.daily.done,
        weeklyTarget: s.goals.weekly.target,
        weeklyDone: s.goals.weekly.done,
        openTasks: openTasks.length,
        overdue: s.overdue.length,
        doneToday: s.doneToday,
        streak: s.streak,
        last7: s.last7,
        prev7: s.prev7,
        onTimeRate: s.hitRate,
        libraryCount: data ? data.libraryCount : 0,
        highOpen: s.mix.High,
        mediumOpen: s.mix.Medium,
        lowOpen: s.mix.Low,
        teamCount: teamCount || 0,
        friendCount: friendCount || 0
      },
      planTasks: openTasks.map((task) => ({ title: task.title, priority: task.priority, dueDate: task.dueDate }))
    };
    if (aiWired) return;
    aiWired = true;

    const report = $("ai-report");
    const explain = $("ai-explain");
    const plan = $("ai-plan");
    if (!report || !explain || !plan) return;

    report.addEventListener("click", async () => {
      if (!aiState) return;
      const out = $("ai-report-out");
      UI.setLoading(report, true, "Building…");
      try {
        const result = await Api.post("/ai/me/report", aiState.facts);
        UI.clear(out);
        out.appendChild(UI.el("div", { class: "ai-report" }, [
          UI.el("strong", { class: "ai-report-headline", text: result.headline }),
          UI.el("p", { text: result.status }),
          result.warning ? UI.el("p", { class: "ai-warning", text: result.warning }) : null,
          (result.wins || []).length ? UI.el("div", { class: "ai-report-block" }, [
            UI.el("span", { class: "ai-report-label", text: "Going well" }),
            UI.el("ul", null, result.wins.map((win) => UI.el("li", { text: win })))
          ]) : null,
          (result.nextSteps || []).length ? UI.el("div", { class: "ai-report-block" }, [
            UI.el("span", { class: "ai-report-label", text: "What to do next" }),
            UI.el("ul", null, result.nextSteps.map((step) => UI.el("li", { text: step })))
          ]) : null
        ]));
      } catch (error) {
        out.textContent = error.message;
      } finally {
        UI.setLoading(report, false);
      }
    });

    explain.addEventListener("click", async () => {
      if (!aiState) return;
      const out = $("ai-explain-out");
      UI.setLoading(explain, true, "Thinking...");
      try {
        const result = await Api.post("/ai/dashboard/explain", aiState.facts);
        out.textContent = result.text;
      } catch (error) {
        out.textContent = error.message;
      } finally {
        UI.setLoading(explain, false);
      }
    });

    plan.addEventListener("click", async () => {
      if (!aiState) return;
      const out = $("ai-plan-out");
      const minutes = Number($("ai-minutes").value) || 120;
      UI.setLoading(plan, true, "Thinking...");
      try {
        const result = await Api.post("/ai/dashboard/day-plan", { availableMinutes: minutes, openTasks: aiState.planTasks });
        UI.clear(out);
        if (result.note) out.appendChild(UI.el("p", { class: "ai-note", text: result.note }));
        (result.blocks || []).forEach((block) => {
          out.appendChild(UI.el("div", { class: "ai-block" }, [
            UI.el("div", { class: "ai-block-head" }, [
              UI.el("strong", { text: block.order + ". " + block.title }),
              UI.el("span", { class: "ai-block-min", text: block.minutes + " min" })
            ]),
            UI.el("small", { class: "ai-block-why", text: block.why })
          ]));
        });
        out.appendChild(UI.el("a", { class: "btn btn-sm", href: "/focus", text: "Open Focus" }));
      } catch (error) {
        UI.clear(out);
        out.textContent = error.message;
      } finally {
        UI.setLoading(plan, false);
      }
    });
  }

  async function renderTeams(teams) {
    const host = $("dx-teams");
    UI.clear(host);
    if (!teams.length) {
      host.appendChild(UI.emptyState("◎", "No teams yet", "Study rooms, chat and a leaderboard are waiting.", { label: "Create or join a team", onClick: () => { location.href = "/teams"; } }));
      return;
    }
    teams.slice(0, 6).forEach((team) => host.appendChild(UI.el("div", { class: "dx-row dx-team", dataset: { team: String(team.teamId) } }, [
      UI.el("span", { class: "dx-team-mark", text: "#" }),
      UI.el("div", { class: "dx-row-main" }, [
        UI.el("strong", { class: "dx-row-title", text: team.name }),
        UI.el("small", { class: "dx-team-rank", text: plural(team.memberCount, "member") })
      ]),
      team.hasActiveSession && team.activeSessionId
        ? UI.el("a", { class: "btn btn-sm btn-primary", href: "/session-room?sessionId=" + team.activeSessionId, text: "Join live" })
        : UI.el("a", { class: "btn btn-sm", href: "/teams?teamId=" + team.teamId, text: "Open" })
    ])));
    // Ranks need one request per team; do it after first paint so the card never blocks the page.
    const mine = String(user.userId || "");
    const rooms = await Promise.allSettled(teams.slice(0, 6).map((t) => Api.get("/teams/" + t.teamId)));
    rooms.forEach((result, index) => {
      if (result.status !== "fulfilled") return;
      const me = (result.value.members || []).find((m) => String(m.userId) === mine);
      const row = host.querySelector('[data-team="' + teams[index].teamId + '"] .dx-team-rank');
      if (me && row) row.textContent = "Rank #" + me.rank + " of " + result.value.memberCount + " · " + plural(me.totalCompleted || 0, "task") + " done";
    });
  }

  function renderPeople(friends) {
    const host = $("dx-people");
    UI.clear(host);
    const list = (friends && friends.friends) || [];
    const requests = ((friends && friends.requests) || []).filter((r) => r.incoming);
    const online = list.filter((f) => f.isOnline);
    $("dx-people-sub").textContent = list.length ? plural(list.length, "friend") + " · " + online.length + " online" : "No friends yet";

    if (requests.length) {
      host.appendChild(UI.el("a", { class: "dx-request", href: "/friends" }, [
        UI.el("strong", { text: plural(requests.length, "friend request") }),
        UI.el("small", { text: requests.slice(0, 2).map((r) => r.name).join(", ") + (requests.length > 2 ? " and more" : "") + " · Review →" })
      ]));
    }
    const faces = (online.length ? online : list).slice(0, 6);
    if (faces.length) {
      host.appendChild(UI.el("div", { class: "dx-faces" }, faces.map((friend) => UI.el("a", {
        class: "dx-face", href: "/friends?dm=" + encodeURIComponent(friend.userId) + "&name=" + encodeURIComponent(friend.name), title: "Message " + friend.name
      }, [UI.avatarElement({ userId: friend.userId, name: friend.name, avatarUrl: friend.avatarUrl }, ""), UI.el("span", { class: "dx-face-dot" + (friend.isOnline ? " on" : "") })]))));
    }
    const id = String(user.userId || "");
    host.appendChild(UI.el("div", { class: "dx-myid" }, [
      UI.el("small", { text: "Your ID — share it so people can add you" }),
      UI.el("div", { class: "dx-myid-row" }, [
        UI.el("code", { text: id ? window.App.shortId(id) : "…" }),
        UI.el("button", { class: "btn btn-sm", type: "button", text: "Copy ID", onclick: () => window.App.copyText(id, "Your ID is copied.") }),
        UI.el("button", { class: "btn btn-sm btn-primary", type: "button", text: "Copy link", onclick: () => window.App.copyText(window.App.friendLink(), "Friend link copied.") })
      ])
    ]));
  }


  /* ------------------------------------------------------------------- load */
  function skeletons() {
    const host = $("dx-kpis");
    UI.clear(host);
    for (let i = 0; i < 6; i += 1) host.appendChild(UI.el("div", { class: "dx-kpi skeleton" }));
  }

  async function load() {
    const [dash, open, done, teams, friends] = await Promise.allSettled([
      Api.get("/dashboard"), Api.get("/tasks?status=open"), Api.get("/tasks?status=done"), Api.get("/teams"), Api.get("/friends")
    ]);
    if (dash.status === "rejected" && open.status === "rejected") {
      UI.toast((dash.reason && dash.reason.message) || "Could not load your dashboard.", "error");
    }
    const dashboard = settled(dash, null);
    const openTasks = settled(open, []);
    const doneTasks = settled(done, []);
    const teamList = settled(teams, []);
    const friendData = settled(friends, { friends: [], requests: [] });
    data = dashboard;

    const s = analyse(openTasks, doneTasks, dashboard);
    renderHeader(s, openTasks);
    renderKpis(s, openTasks);
    renderUpNext(s, openTasks);
    renderWeek((dashboard && dashboard.weekChart) || [], s);
    renderHeatmap(s);
    renderInsights(s);
    renderMix(s, openTasks);
    renderNextSteps(s, openTasks);
    renderAiCard(s, openTasks, teamList.length, (friendData.friends || []).length);
    renderPeople(friendData);
    $("library-count").textContent = dashboard ? dashboard.libraryCount : 0;
    renderTeams(teamList).catch(() => {});
  }

  /* ------------------------------------------------------------- interaction */
  $("dx-quickadd").addEventListener("submit", async (event) => {
    event.preventDefault();
    const input = $("dx-quickadd-input");
    const title = input.value.trim();
    if (!title) return;
    input.disabled = true;
    try {
      await Api.post("/tasks", { title, priority: "Medium", dueDate: UI.todayDate() });
      input.value = "";
      await load();
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      input.disabled = false;
      input.focus();
    }
  });
  $("dx-add-task").addEventListener("click", () => window.App.openQuickTask());
  $("dx-add-friend").addEventListener("click", () => window.App.openAddPeople());
  window.addEventListener("ff:tasks-changed", load);
  window.addEventListener("ff:friends-changed", () => Api.get("/friends").then(renderPeople).catch(() => {}));
  window.addEventListener("ff:theme-change", () => { if (data) load(); });

  $("edit-goals").addEventListener("click", () => {
    const current = data ? data.goals : { daily: { target: 3 }, weekly: { target: 15 } };
    const daily = UI.el("input", { class: "input", type: "number", min: "1", max: "1000", value: current.daily.target || 3 });
    const weekly = UI.el("input", { class: "input", type: "number", min: "1", max: "1000", value: current.weekly.target || 15 });
    const body = UI.el("form", { id: "goals-form" }, [
      UI.field("Daily target", daily, "Tasks you want to finish today."),
      UI.field("Weekly target", weekly, "Tasks you want to finish this week.")
    ]);
    body.addEventListener("submit", (event) => event.preventDefault());
    UI.modal({
      title: "Edit goals",
      body,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Save goals",
          className: "btn-primary",
          onClick: async ({ button }) => {
            const d = Number(daily.value);
            const w = Number(weekly.value);
            if (!Number.isInteger(d) || d < 1 || d > 1000) { UI.showFieldError(daily, "Enter a number between 1 and 1000."); return false; }
            if (!Number.isInteger(w) || w < 1 || w > 1000) { UI.showFieldError(weekly, "Enter a number between 1 and 1000."); return false; }
            UI.setLoading(button, true, "Saving…");
            try {
              await Api.put("/goals/Daily", { targetTasks: d });
              await Api.put("/goals/Weekly", { targetTasks: w });
              UI.toast("Goals updated.", "success");
              await load();
            } catch (error) {
              UI.toast(error.message, "error");
              UI.setLoading(button, false);
              return false;
            }
          }
        }
      ]
    });
  });

  skeletons();
  $("greeting").textContent = greetingText();
  $("today-label").textContent = new Date().toLocaleDateString(undefined, { weekday: "long", month: "long", day: "numeric" });
  load();
})();
