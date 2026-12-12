/* Tasks: list, filters, inline add, edit/delete, start focus dialog. */
(function () {
  "use strict";

  let tasks = [];
  let filter = "today";
  let view = "matrix";
  let openCount = 0;
  const groupsEl = document.getElementById("task-groups");
  const matrixEl = document.getElementById("task-matrix");
  const filtersEl = document.getElementById("task-filters");
  const startButton = document.getElementById("start-focus");
  const summaryButton = document.getElementById("ai-tasks-summary");
  const summaryOut = document.getElementById("ai-tasks-summary-out");
  const dueInput = document.getElementById("task-due");
  const prioritySelect = document.getElementById("task-priority");
  const quadrantSelect = document.getElementById("task-quadrant");
  const priorityLabel = document.getElementById("task-priority-label");
  dueInput.value = UI.todayDate();

  const QUADRANT_PRIORITY = { do: "High", schedule: "Medium", delegate: "Medium", eliminate: "Low" };
  const QUADRANT_KEYS = ["do", "schedule", "delegate", "eliminate"];

  function applyPriorityControl() {
    const matrix = view === "matrix";
    prioritySelect.hidden = matrix;
    quadrantSelect.hidden = !matrix;
    priorityLabel.textContent = matrix ? tr("Category") : tr("Priority");
    priorityLabel.setAttribute("for", matrix ? "task-quadrant" : "task-priority");
  }

  function isTodayOrOverdue(task) {
    return task.dueDate <= UI.todayDate();
  }

  function filteredTasks() {
    const today = UI.todayDate();
    switch (filter) {
      case "today":
        return tasks.filter((task) => task.dueDate <= today);
      case "upcoming":
        return tasks.filter((task) => task.dueDate > today && !task.isDone);
      case "done":
        return tasks.filter((task) => task.isDone);
      default:
        return tasks.slice();
    }
  }

  function updateStartButton() {
    startButton.disabled = openCount === 0;
    startButton.title = openCount === 0 ? "Add an open task before starting a focus session." : "Start a focus session";
  }

  async function toggleTask(task, isDone, checkbox) {
    checkbox.disabled = true;
    try {
      const updated = await Api.patch("/tasks/" + task.taskId + "/done", { isDone });
      Object.assign(task, updated);
      openCount += isDone ? -1 : 1;
      openCount = Math.max(0, openCount);
      updateStartButton();
      render();
    } catch (error) {
      checkbox.checked = !isDone;
      checkbox.disabled = false;
      UI.toast(error.message, "error");
    }
  }

  function breakDown(task) {
    const body = UI.el("div", { class: "ai-breakdown" }, UI.loadingBlock("Breaking it down…"));
    const controller = UI.modal({
      title: "Break down task",
      body,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Add selected",
          className: "btn-primary",
          onClick: async ({ button }) => {
            const boxes = Array.from(body.querySelectorAll("input[data-subtask]"));
            if (!boxes.length) {
              UI.toast("Nothing to add. Close this dialog or try again.", "info");
              return false;
            }
            const selected = boxes.filter((box) => box.checked);
            if (!selected.length) {
              UI.toast("Select at least one subtask.", "error");
              return false;
            }
            UI.setLoading(button, true, "Adding…");
            try {
              for (const box of selected) {
                await Api.post("/tasks", {
                  title: box.dataset.title,
                  priority: task.priority,
                  dueDate: task.dueDate
                });
              }
              UI.toast(selected.length + " task" + (selected.length === 1 ? "" : "s") + " added.", "success");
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

    Api.post("/ai/tasks/breakdown", { title: task.title, priority: task.priority, dueDate: task.dueDate })
      .then((result) => {
        UI.clear(body);
        if (result.note) body.appendChild(UI.el("p", { class: "ai-note", text: result.note }));
        (result.subtasks || []).forEach((subtask) => {
          const checkbox = UI.el("input", { type: "checkbox", checked: true });
          checkbox.dataset.subtask = "1";
          checkbox.dataset.title = subtask.title;
          body.appendChild(UI.el("label", { class: "ai-subtask" }, [
            checkbox,
            UI.el("span", { class: "ai-subtask-title", text: subtask.title }),
            UI.el("span", { class: "ai-subtask-min", text: subtask.minutes + " min" })
          ]));
        });
      })
      .catch((error) => {
        UI.clear(body);
        body.appendChild(UI.el("p", { class: "ai-failure", text: error.message }));
        const manual = UI.el("button", { class: "btn btn-sm", type: "button", text: "Add tasks manually" });
        manual.addEventListener("click", () => controller.close());
        body.appendChild(manual);
      });
  }

  function taskRow(task) {
    const checkbox = UI.el("input", {
      class: "task-check",
      type: "checkbox",
      checked: task.isDone,
      "aria-label": (task.isDone ? "Mark " + task.title + " as not done" : "Mark " + task.title + " done")
    });
    checkbox.addEventListener("change", () => toggleTask(task, checkbox.checked, checkbox));

    const title = UI.el("div", { class: "task-title", text: task.title });
    if (task.isDone) title.style.textDecoration = "line-through";

    const meta = UI.el("div", { class: "task-meta" }, [
      UI.priorityChip(task.priority),
      UI.el("span", { text: "Due " + UI.formatDate(task.dueDate) })
    ]);
    if (task.dueDate < UI.todayDate() && !task.isDone) {
      meta.appendChild(UI.el("span", { class: "badge badge-danger", text: "Overdue" }));
    }

    const breakdown = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: "Break down", "aria-label": "Break down " + task.title });
    breakdown.addEventListener("click", () => breakDown(task));
    const edit = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: "Edit", "aria-label": "Edit " + task.title });
    edit.addEventListener("click", () => editTask(task));
    const remove = UI.el("button", { class: "btn btn-ghost btn-sm danger", type: "button", text: "Delete", "aria-label": "Delete " + task.title });
    remove.addEventListener("click", async () => {
      const ok = await UI.confirmDialog({
        title: "Delete task?",
        message: "“" + task.title + "” will be removed. This cannot be undone.",
        confirmLabel: "Delete task"
      });
      if (!ok) return;
      try {
        await Api.del("/tasks/" + task.taskId);
        tasks = tasks.filter((t) => t.taskId !== task.taskId);
        if (!task.isDone) openCount = Math.max(0, openCount - 1);
        updateStartButton();
        render();
        UI.toast("Task deleted.", "success");
      } catch (error) {
        UI.toast(error.message, "error");
      }
    });

    return UI.el("div", { class: "task-row " + UI.priorityClass(task.priority) + (task.isDone ? " done" : "") }, [
      checkbox,
      UI.el("div", { class: "task-main" }, [title, meta]),
      UI.el("div", { class: "task-actions" }, [task.isDone ? null : breakdown, edit, remove])
    ]);
  }

  const QUADRANTS = [
    { key: "do", title: "Do first", hint: "Important · Urgent", className: "q1" },
    { key: "schedule", title: "Schedule", hint: "Important · Not urgent", className: "q2" },
    { key: "delegate", title: "Delegate", hint: "Not important · Urgent", className: "q3" },
    { key: "eliminate", title: "Eliminate", hint: "Not important · Not urgent", className: "q4" }
  ];

  function tr(text) {
    return window.FocusFlowI18n && typeof window.FocusFlowI18n.t === "function"
      ? window.FocusFlowI18n.t(text)
      : text;
  }

  function quadrantOf(task) {
    if (task.quadrant && QUADRANT_KEYS.indexOf(task.quadrant) !== -1) {
      return task.quadrant;
    }
    const urgent = task.dueDate <= UI.todayDate();
    const important = task.priority !== "Low";
    if (important) return urgent ? "do" : "schedule";
    return urgent ? "delegate" : "eliminate";
  }

  function renderMatrix() {
    UI.clear(matrixEl);
    const open = tasks
      .filter((task) => !task.isDone)
      .sort((a, b) => a.dueDate.localeCompare(b.dueDate) || a.taskId - b.taskId);

    if (!open.length) {
      matrixEl.appendChild(UI.emptyState("✓", tr("Nothing left to plan"), tr("Add a task above and it will land in the right quadrant."), {
        label: tr("Add a task"),
        onClick: () => document.getElementById("task-title").focus()
      }));
      return;
    }

    const grid = UI.el("div", { class: "eisenhower-grid" });
    QUADRANTS.forEach((quadrant) => {
      const items = open.filter((task) => quadrantOf(task) === quadrant.key);
      const card = UI.el("section", { class: "quadrant " + quadrant.className });
      card.appendChild(UI.el("div", { class: "quadrant-head" }, [
        UI.el("span", { class: "quadrant-title", text: tr(quadrant.title) }),
        UI.el("span", { class: "quadrant-count", text: String(items.length) })
      ]));
      card.appendChild(UI.el("div", { class: "quadrant-hint", text: tr(quadrant.hint) }));
      if (!items.length) {
        card.appendChild(UI.el("p", { class: "quadrant-empty", text: tr("Nothing here.") }));
      } else {
        items.forEach((task) => card.appendChild(taskRow(task)));
      }
      grid.appendChild(card);
    });
    matrixEl.appendChild(grid);
  }

  function render() {
    applyPriorityControl();
    if (view === "matrix") {
      if (filtersEl) filtersEl.hidden = true;
      groupsEl.hidden = true;
      matrixEl.hidden = false;
      renderMatrix();
      return;
    }

    if (filtersEl) filtersEl.hidden = false;
    matrixEl.hidden = true;
    groupsEl.hidden = false;
    UI.clear(groupsEl);
    const list = filteredTasks();
    if (!list.length) {
      const messages = {
        today: ["✓", "Nothing due today", "Add a task above or enjoy the breathing room."],
        upcoming: ["▷", "No upcoming tasks", "Future plans will show up here."],
        done: ["✓", "Nothing finished yet", "Tick a task and it will land here."],
        all: ["○", "No tasks yet", "Add your first task above to get started."]
      };
      const message = messages[filter];
      groupsEl.appendChild(UI.emptyState(message[0], message[1], message[2], {
        label: "Add a task",
        onClick: () => document.getElementById("task-title").focus()
      }));
      return;
    }

    const groups = UI.groupTasks(list);
    ["High", "Medium", "Low"].forEach((priority) => {
      const items = groups[priority];
      if (!items.length) return;
      const section = UI.el("section", { class: "priority-group" });
      section.appendChild(UI.el("div", { class: "priority-head " + priority.toLowerCase() }, [
        UI.el("span", { class: "dot", "aria-hidden": "true" }),
        UI.el("span", { text: priority }),
        UI.el("span", { class: "count", text: String(items.length) })
      ]));
      items.forEach((task) => section.appendChild(taskRow(task)));
      groupsEl.appendChild(section);
    });
  }

  async function summarizeTasks() {
    if (!summaryButton || !summaryOut) return;
    UI.setLoading(summaryButton, true, "Summarizing…");
    summaryOut.textContent = "Thinking…";
    try {
      const result = await Api.post("/ai/tasks/summarize", {
        tasks: tasks.map((task) => ({
          title: task.title,
          priority: task.priority,
          dueDate: task.dueDate,
          isDone: task.isDone
        }))
      });
      summaryOut.textContent = result.text;
    } catch (error) {
      summaryOut.textContent = error.message;
    } finally {
      UI.setLoading(summaryButton, false);
    }
  }

  function editTask(task) {
    const isMatrix = view === "matrix";
    const title = UI.el("input", { class: "input", type: "text", value: task.title, maxlength: "200" });
    const category = UI.el("select", { class: "select" }, isMatrix
      ? QUADRANTS.map((quadrant) => UI.el("option", { value: quadrant.key, text: tr(quadrant.title), selected: quadrant.key === quadrantOf(task) }))
      : ["High", "Medium", "Low"].map((value) => UI.el("option", { value, text: value, selected: value === task.priority })));
    const due = UI.el("input", { class: "input", type: "date", value: task.dueDate });
    const body = UI.el("form", null, [
      UI.field("Title", title),
      UI.field(isMatrix ? tr("Category") : tr("Priority"), category),
      UI.field("Due date", due)
    ]);
    UI.modal({
      title: "Edit task",
      body,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Save changes",
          className: "btn-primary",
          onClick: async ({ button }) => {
            if (!title.value.trim()) {
              UI.showFieldError(title, "Enter a task title.");
              return false;
            }
            if (!due.value) {
              UI.showFieldError(due, "Choose a due date.");
              return false;
            }
            UI.setLoading(button, true, "Saving…");
            try {
              const payload = {
                title: title.value.trim(),
                dueDate: due.value,
                priority: isMatrix ? QUADRANT_PRIORITY[category.value] : category.value,
                quadrant: isMatrix ? category.value : null
              };
              const updated = await Api.put("/tasks/" + task.taskId, payload);
              Object.assign(task, updated);
              render();
              UI.toast("Task updated.", "success");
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

  async function load() {
    const target = view === "matrix" ? matrixEl : groupsEl;
    UI.clear(target);
    target.appendChild(UI.loadingBlock("Loading tasks…"));
    try {
      tasks = await Api.get("/tasks?status=all");
      openCount = tasks.filter((task) => !task.isDone).length;
      updateStartButton();
      render();
    } catch (error) {
      UI.clear(target);
      target.appendChild(UI.errorBlock(error.message, load));
    }
  }

  document.querySelectorAll(".view-tab").forEach((tab) => {
    tab.addEventListener("click", () => {
      view = tab.dataset.view;
      document.querySelectorAll(".view-tab").forEach((other) => {
        other.classList.toggle("active", other === tab);
        other.setAttribute("aria-selected", other === tab ? "true" : "false");
      });
      render();
    });
  });

  document.querySelectorAll(".filter-tab").forEach((tab) => {
    tab.addEventListener("click", () => {
      filter = tab.dataset.filter;
      document.querySelectorAll(".filter-tab").forEach((other) => {
        other.classList.toggle("active", other === tab);
        other.setAttribute("aria-selected", other === tab ? "true" : "false");
      });
      render();
    });
  });

  document.getElementById("add-task-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    const title = document.getElementById("task-title");
    const button = document.getElementById("add-task-submit");
    if (!title.value.trim()) {
      UI.showFieldError(title, "Enter a task title.");
      title.focus();
      return;
    }
    if (!dueInput.value) {
      UI.showFieldError(dueInput, "Choose a due date.");
      return;
    }
    UI.setLoading(button, true, "Adding…");
    try {
      const isMatrix = view === "matrix";
      const created = await Api.post("/tasks", {
        title: title.value.trim(),
        dueDate: dueInput.value,
        priority: isMatrix ? QUADRANT_PRIORITY[quadrantSelect.value] : prioritySelect.value,
        quadrant: isMatrix ? quadrantSelect.value : null
      });
      tasks.push(created);
      openCount++;
      updateStartButton();
      title.value = "";
      UI.clearFieldErrors(document.getElementById("add-task-form"));
      render();
      title.focus();
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      UI.setLoading(button, false);
    }
  });

  startButton.addEventListener("click", () => {
    let mode = "Pomodoro";
    const modeCards = [];
    const minutesGrid = UI.el("div", { class: "minutes-grid mt-4" });
    const focus = UI.el("input", { class: "input", type: "number", min: "1", max: "180", value: "25" });
    const breakInput = UI.el("input", { class: "input", type: "number", min: "1", max: "180", value: "5" });
    const longBreak = UI.el("input", { class: "input", type: "number", min: "1", max: "180", value: "15" });
    minutesGrid.append(
      UI.field("Focus minutes", focus),
      UI.field("Break minutes", breakInput),
      UI.field("Long break", longBreak)
    );

    function selectMode(value) {
      mode = value;
      modeCards.forEach((card) => card.classList.toggle("selected", card.dataset.mode === value));
      minutesGrid.hidden = value !== "Pomodoro";
    }

    function modeCard(value, icon, title, description) {
      const card = UI.el("button", { class: "mode-card" + (value === "Pomodoro" ? " selected" : ""), type: "button", dataset: { mode: value } }, [
        UI.el("span", { class: "mode-icon", "aria-hidden": "true", text: icon }),
        UI.el("span", { class: "mode-title", text: title }),
        UI.el("span", { class: "mode-desc", text: description })
      ]);
      card.addEventListener("click", () => selectMode(value));
      modeCards.push(card);
      return card;
    }

    const body = UI.el("div", null, [
      UI.el("p", { class: "muted small", text: openCount + " open task" + (openCount === 1 ? "" : "s") + " will be ready in your focus box. Tasks due today or earlier are added automatically." }),
      UI.el("div", { class: "mode-options mt-4" }, [
        modeCard("Pomodoro", "◷", "Pomodoro timer", "Focus and break cycles to keep your energy steady."),
        modeCard("Normal", "◔", "Normal clock", "A simple count-up timer with no breaks.")
      ]),
      minutesGrid
    ]);

    UI.modal({
      title: "Start a focus session",
      body,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Start focus",
          className: "btn-primary",
          onClick: async ({ button }) => {
            const payload = { timerMode: mode };
            if (mode === "Pomodoro") {
              const f = Number(focus.value);
              const b = Number(breakInput.value);
              const l = Number(longBreak.value);
              if (!Number.isInteger(f) || f < 1 || f > 180 || !Number.isInteger(b) || b < 1 || b > 180 || !Number.isInteger(l) || l < 1 || l > 180) {
                UI.toast("Minutes must be between 1 and 180.", "error");
                return false;
              }
              payload.focusMinutes = f;
              payload.breakMinutes = b;
              payload.longBreakMinutes = l;
            }
            UI.setLoading(button, true, "Starting…");
            try {
              const session = await Api.post("/sessions", payload);
              location.href = "/focus?sessionId=" + session.sessionId;
            } catch (error) {
              if (error.code === "solo_session_active" || error.code === "team_session_active") {
                try {
                  const active = await Api.get("/sessions/active");
                  if (active) {
                    location.href = (active.teamId ? "/session-room" : "/focus") + "?sessionId=" + active.sessionId;
                    return false;
                  }
                } catch {
                  /* fall through */
                }
              }
              UI.toast(error.message, "error");
              UI.setLoading(button, false);
              return false;
            }
          }
        }
      ]
    });
  });

  if (summaryButton) summaryButton.addEventListener("click", summarizeTasks);

  load();
})();
