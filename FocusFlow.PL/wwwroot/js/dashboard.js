/* Dashboard: goals, charts, today's tasks and library summary. */
(function () {
  "use strict";

  const greeting = document.getElementById("greeting");
  const todayLabel = document.getElementById("today-label");
  const user = Api.getUser();
  if (user) greeting.textContent = "Hello, " + (user.fullName || user.name || "there").split(" ")[0];
  todayLabel.textContent = new Date().toLocaleDateString(undefined, { weekday: "long", month: "long", day: "numeric" });

  let dashboard = null;
  let weekChart = null;
  let teamChart = null;

  function pct(done, target) {
    if (!target) return 0;
    return Math.min(100, Math.round((done / target) * 100));
  }

  function setGoalPill(prefix, goal) {
    document.getElementById(prefix + "-pill").innerHTML = "";
    const value = document.getElementById(prefix + "-pill");
    value.append(String(goal.done), document.createTextNode(" / "));
    value.append(UI.el("small", { text: String(goal.target) }));
    document.getElementById(prefix + "-bar").style.width = pct(goal.done, goal.target) + "%";
    const ringPct = pct(goal.done, goal.target);
    const ring = document.getElementById(prefix + "-ring");
    ring.style.setProperty("--pct", ringPct);
    document.getElementById(prefix + "-ring-value").textContent = ringPct + "%";
    document.getElementById(prefix + "-ring-label").textContent = goal.done + " of " + goal.target + " tasks";
  }

  function fallbackBars(canvas, labels, values, horizontal) {
    const parent = canvas.parentElement;
    const box = UI.el("div", { class: "grid", style: "height:100%;align-content:end;grid-template-columns:" + (horizontal ? "1fr" : "repeat(" + values.length + ",1fr)") + ";gap:8px" });
    const max = Math.max(1, ...values);
    values.forEach((value, index) => {
      const column = UI.el("div", { class: "stack", style: "gap:4px;justify-content:end;align-items:center" });
      const bar = UI.el("div", { style: "width:" + (horizontal ? Math.max(2, (value / max) * 100) + "%" : "60%") + ";height:" + (horizontal ? "14px" : Math.max(4, (value / max) * 140) + "px") + ";background:var(--c-primary);border-radius:6px" });
      if (horizontal) {
        column.style.display = "grid";
        column.style.gridTemplateColumns = "70px 1fr 24px";
        column.style.alignItems = "center";
        column.appendChild(UI.el("span", { class: "small truncate", text: labels[index] }));
        column.appendChild(bar);
        column.appendChild(UI.el("span", { class: "small strong", text: String(value) }));
      } else {
        column.appendChild(bar);
        column.appendChild(UI.el("span", { class: "small muted", text: labels[index] }));
      }
      box.appendChild(column);
    });
    canvas.hidden = true;
    parent.appendChild(box);
  }

  function renderWeekChart(points) {
    const canvas = document.getElementById("week-chart");
    const labels = points.map((point) => new Date(point.date + "T00:00:00").toLocaleDateString(undefined, { weekday: "short" }));
    const values = points.map((point) => point.count);
    if (!values.some((v) => v > 0)) {
      document.getElementById("week-chart-empty").hidden = false;
    }
    if (typeof Chart === "undefined") {
      fallbackBars(canvas, labels, values, false);
      return;
    }
    const max = Math.max(...values);
    const colors = values.map((value) => value === max && max > 0 ? "#4747B8" : "#5B5BD6");
    weekChart = new Chart(canvas, {
      type: "bar",
      data: {
        labels,
        datasets: [{
          data: values,
          backgroundColor: colors,
          borderRadius: 6,
          maxBarThickness: 34
        }]
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: { legend: { display: false }, tooltip: { displayColors: false, callbacks: { label: (ctx) => ctx.parsed.y + " finished" } } },
        scales: {
          x: { grid: { display: false }, border: { display: false }, ticks: { color: "#6B6C85" } },
          y: { beginAtZero: true, ticks: { precision: 0, color: "#6B6C85" }, grid: { color: "#EEEEF4" }, border: { display: false } }
        }
      }
    });
  }

  function renderTeamChart(teams) {
    const canvas = document.getElementById("team-chart");
    const empty = document.getElementById("team-chart-empty");
    if (!teams.length) {
      empty.hidden = false;
      canvas.hidden = true;
      document.getElementById("team-list").appendChild(
        UI.emptyState("◎", "No teams yet", "Create a team or join one to study together.", { label: "Go to Teams", onClick: () => location.href = "teams.html" })
      );
      return;
    }
    const labels = teams.map((team) => team.name);
    const values = teams.map((team) => team.totalCompleted);
    if (typeof Chart === "undefined") {
      fallbackBars(canvas, labels, values, true);
    } else {
      teamChart = new Chart(canvas, {
        type: "bar",
        data: {
          labels,
          datasets: [{ data: values, backgroundColor: "#8A5CF6", borderRadius: 6, maxBarThickness: 34 }]
        },
        options: {
          responsive: true,
          maintainAspectRatio: false,
          plugins: { legend: { display: false }, tooltip: { displayColors: false } },
          scales: {
            x: { grid: { display: false }, border: { display: false }, ticks: { color: "#6B6C85" } },
            y: { beginAtZero: true, ticks: { precision: 0, color: "#6B6C85" }, grid: { color: "#EEEEF4" }, border: { display: false } }
          }
        }
      });
    }
    const list = document.getElementById("team-list");
    teams.forEach((team) => {
      list.appendChild(UI.el("div", { class: "team-mini" }, [
        UI.el("div", { class: "grow" }, [
          UI.el("div", { class: "row between" }, [
            UI.el("span", { class: "small strong", text: team.name }),
            UI.el("span", { class: "small muted", text: team.totalCompleted + " done" })
          ]),
          UI.el("div", { class: "team-mini-bar" }, [
            (() => {
              const max = Math.max(1, ...values);
              const span = UI.el("span");
              span.style.width = Math.max(3, (team.totalCompleted / max) * 100) + "%";
              return span;
            })()
          ])
        ])
      ]));
    });
  }

  async function renderTodayTasks() {
    const container = document.getElementById("today-tasks");
    UI.clear(container);
    container.appendChild(UI.loadingBlock("Loading today's tasks…"));
    try {
      const today = UI.todayDate();
      const tasks = await Api.get("/tasks?date=" + today + "&status=open");
      UI.clear(container);
      if (!tasks.length) {
        container.appendChild(UI.emptyState("✓", "Nothing due today", "Enjoy the breathing room, or plan something small.", { label: "Add a task", onClick: () => location.href = "tasks.html" }));
        return;
      }
      tasks.slice(0, 5).forEach((task) => {
        const checkbox = UI.el("input", { class: "task-check", type: "checkbox", "aria-label": "Mark " + task.title + " done" });
        checkbox.addEventListener("change", async () => {
          checkbox.disabled = true;
          try {
            await Api.patch("/tasks/" + task.taskId + "/done", { isDone: true });
            await load();
          } catch (error) {
            checkbox.checked = false;
            checkbox.disabled = false;
            UI.toast(error.message, "error");
          }
        });
        container.appendChild(UI.el("div", { class: "task-item" }, [
          checkbox,
          UI.el("div", { class: "task-main" }, [
            UI.el("div", { class: "task-title", text: task.title }),
            UI.el("div", { class: "task-meta" }, [
              UI.priorityChip(task.priority),
              UI.el("span", { text: "Due " + UI.formatDate(task.dueDate) })
            ])
          ])
        ]));
      });
      if (tasks.length > 5) {
        const more = UI.el("a", { class: "small", href: "tasks.html", text: "View all " + tasks.length + " open tasks" });
        more.style.display = "inline-block";
        more.style.marginTop = "10px";
        container.appendChild(more);
      }
    } catch (error) {
      UI.clear(container);
      container.appendChild(UI.errorBlock(error.message, renderTodayTasks));
    }
  }

  async function load() {
    try {
      dashboard = await Api.get("/dashboard");
      setGoalPill("daily", dashboard.goals.daily);
      setGoalPill("weekly", dashboard.goals.weekly);
      renderWeekChart(dashboard.weekChart || []);
      renderTeamChart(dashboard.teams || []);
      document.getElementById("library-count").textContent = dashboard.libraryCount;
      document.getElementById("library-caption").textContent = dashboard.libraryCount === 1 ? "item saved" : "items saved";
      document.getElementById("open-tasks-count").textContent = dashboard.openTasksCount;
      await renderTodayTasks();
    } catch (error) {
      UI.toast(error.message, "error");
    }
  }

  document.getElementById("edit-goals").addEventListener("click", () => {
    if (!dashboard) return;
    const daily = UI.el("input", { class: "input", type: "number", min: "1", max: "1000", value: dashboard.goals.daily.target });
    const weekly = UI.el("input", { class: "input", type: "number", min: "1", max: "1000", value: dashboard.goals.weekly.target });
    const body = UI.el("form", { id: "goals-form" }, [
      UI.field("Daily target", daily, "Tasks you want to finish today."),
      UI.field("Weekly target", weekly, "Tasks you want to finish this week.")
    ]);
    const dialog = UI.modal({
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
            if (!Number.isInteger(d) || d < 1 || d > 1000) {
              UI.showFieldError(daily, "Enter a number between 1 and 1000.");
              return false;
            }
            if (!Number.isInteger(w) || w < 1 || w > 1000) {
              UI.showFieldError(weekly, "Enter a number between 1 and 1000.");
              return false;
            }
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

  load();
})();
