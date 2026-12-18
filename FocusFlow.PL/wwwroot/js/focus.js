/* Solo focus session: authoritative timer, focus box, results. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }

  const sessionParam = UI.getParam("sessionId");
  const sessionId = sessionParam ? Number(sessionParam) : NaN;
  const loading = document.getElementById("session-loading");
  const content = document.getElementById("session-content");
  const errorBox = document.getElementById("session-error");
  const timerValue = document.getElementById("timer-value");
  const timerPhase = document.getElementById("timer-phase");
  const timerSub = document.getElementById("timer-sub");
  const toggleButton = document.getElementById("timer-toggle");
  const skipButton = document.getElementById("skip-break");
  const endButton = document.getElementById("end-session");
  const box = document.getElementById("focus-box");
  const summary = document.getElementById("box-summary");
  const addForm = document.getElementById("add-session-task");
  const addTitle = document.getElementById("new-task-title");
  const addPriority = document.getElementById("new-task-priority");
  const addSubmit = document.getElementById("add-session-task-submit");
  const dots = document.getElementById("timer-dots");

  let session = null;
  let timer = null;
  let localSyncAt = 0;
  let pollHandle = null;
  let tickHandle = null;
  let refreshing = false;
  let lastPhase = null;
  let congratsShown = false;

  function parseUtc(value) {
    if (!value) return new Date();
    if (/[zZ]$|[+-]\d\d:\d\d$/.test(value)) return new Date(value);
    return new Date(value + "Z");
  }

  function phaseLabel(phase) {
    return phase === "LongBreak" ? T("Focus.LongBreak") : phase;
  }

  function syncTimer(state) {
    if (!state) return;
    const previousPhase = timer && timer.phase;
    timer = state;
    localSyncAt = Date.now();
    if (previousPhase && previousPhase !== state.phase && session && session.status === "Active") {
      UI.toast(state.phase === "Focus" ? T("Focus.BreakOver") : (state.phase === "LongBreak" ? T("Focus.LongBreakTime") : T("Focus.BreakTime")), "info", 5000);
    }
    lastPhase = state.phase;
    renderTimer();
  }

  function estimatedElapsed() {
    if (!timer) return 0;
    const base = Number(timer.elapsedSec) || 0;
    if (timer.isPaused) return base;
    return base + (Date.now() - localSyncAt) / 1000;
  }

  function renderTimer() {
    if (!timer) return;
    const elapsed = estimatedElapsed();
    const isNormal = timer.mode === "Normal";
    const remaining = Math.max(0, (timer.phaseDurationSec || 0) - elapsed);
    const total = timer.phaseDurationSec || 0;
    timerValue.closest(".timer-card").style.setProperty("--p", !isNormal && total ? Math.min(100, elapsed / total * 100) : 0);
    timerValue.textContent = UI.formatDuration(isNormal ? elapsed : remaining);
    timerPhase.textContent = isNormal ? T("Focus.NormalClock") : phaseLabel(timer.phase);
    timerSub.textContent = isNormal
      ? (timer.isPaused ? T("Focus.PausedCountsUp") : T("Focus.CountingUp"))
      : (timer.isPaused ? T("Focus.Paused") : T("Focus.PomodoroDot") + " " + phaseLabel(timer.phase));
    toggleButton.textContent = timer.isPaused ? T("Focus.Resume") : T("Focus.Pause");
    toggleButton.disabled = session && session.status !== "Active";
    skipButton.hidden = isNormal || timer.phase === "Focus" || (session && session.status !== "Active");
    endButton.disabled = !session || session.status !== "Active";
    dots.hidden = isNormal;
    if (dots) {
      UI.clear(dots);
      for (let i = 0; i < 4; i++) {
        dots.appendChild(UI.el("span", { class: "timer-dot" + (i === 0 ? " current" : ""), "aria-hidden": "true" }));
      }
    }
  }

  function tick() {
    if (!timer || !session) return;
    renderTimer();
    if (timer.mode === "Pomodoro" && !timer.isPaused && timer.phaseDurationSec > 0) {
      const elapsed = estimatedElapsed();
      if (elapsed >= timer.phaseDurationSec && !refreshing) {
        refreshTimer();
      }
    }
  }

  async function refreshTimer() {
    if (!session || session.status !== "Active" || refreshing) return;
    refreshing = true;
    try {
      const state = await Api.get("/sessions/" + sessionId + "/timer");
      syncTimer(state);
    } catch (error) {
      if (error.status === 404 || error.status === 403) {
        showError(error.message);
      }
    } finally {
      window.setTimeout(() => { refreshing = false; }, 600);
    }
  }

  function renderBox() {
    UI.clear(box);
    const participant = session.participants.find((p) => p.isYou) || session.participants[0];
    const tasks = participant ? participant.tasks : [];
    const done = tasks.filter((task) => task.isChecked).length;
    summary.textContent = T("Dash.RingOfTasks", done, tasks.length);
    if (!tasks.length) {
      box.appendChild(UI.emptyState("○", T("Focus.BoxEmpty"), T("Focus.BoxEmptyHint")));
      return;
    }
    const groups = UI.groupSessionTasks(tasks);
    ["High", "Medium", "Low"].forEach((priority) => {
      const items = groups[priority];
      if (!items.length) return;
      box.appendChild(UI.el("div", { class: "mini-priority " + priority.toLowerCase(), text: T("Common.Priority." + priority) + " (" + items.length + ")" }));
      items.forEach((task) => {
        const checkbox = UI.el("input", { type: "checkbox", checked: task.isChecked, "aria-label": T("Dash.MarkDone", task.title) });
        checkbox.addEventListener("change", () => checkTask(task, checkbox));
        const label = UI.el("label", { class: "mini-task" + (task.isChecked ? " done" : "") }, [checkbox, UI.el("span", { text: task.title })]);
        const remove = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: "×", "aria-label": T("Focus.RemoveAria", task.title), style: "margin-left:auto;padding:0 6px;color:var(--c-text-muted)" });
        remove.addEventListener("click", () => removeTask(task));
        label.appendChild(remove);
        box.appendChild(label);
      });
    });
    if (tasks.length > 0 && done === tasks.length && !congratsShown) {
      congratsShown = true;
      window.setTimeout(showCongratulations, 350);
    }
  }

  async function checkTask(task, checkbox) {
    checkbox.disabled = true;
    try {
      const updated = await Api.patch("/sessions/" + sessionId + "/tasks/" + task.taskId + "/check", { isChecked: checkbox.checked });
      Object.assign(task, updated);
      renderBox();
    } catch (error) {
      checkbox.checked = !checkbox.checked;
      checkbox.disabled = false;
      UI.toast(error.message, "error");
    }
  }

  async function removeTask(task) {
    try {
      await Api.del("/sessions/" + sessionId + "/tasks/" + task.taskId);
      await loadSession(false);
      UI.toast(T("Focus.TaskRemoved"), "success");
    } catch (error) {
      UI.toast(error.message, "error");
    }
  }

  function showCongratulations() {
    if (!session || session.status !== "Active") return;
    UI.modal({
      title: T("Focus.AllDone"),
      body: UI.el("div", { class: "state-panel" }, [
        UI.el("div", { class: "state-icon success", "aria-hidden": "true", text: "✓" }),
        UI.el("h2", { text: T("Focus.Cleared") }),
        UI.el("p", { text: T("Focus.ClearedHint") })
      ]),
      actions: [
        { label: T("Focus.AddMore"), className: "btn-ghost", onClick: () => { addTitle.focus(); } },
        { label: T("Focus.BackToDashboard"), className: "btn", onClick: () => { location.href = "/dashboard"; } },
        { label: T("Focus.Finish"), className: "btn-primary", onClick: async ({ button }) => {
          UI.setLoading(button, true, T("Focus.Finishing"));
          const closed = await closeSession();
          if (!closed) {
            UI.setLoading(button, false);
            return false;
          }
        } }
      ]
    });
  }

  function showResults(results) {
    const list = UI.el("div", { class: "results-list" });
    results.forEach((result) => {
      list.appendChild(UI.el("div", { class: "result-row" + (result.rank === 1 ? " winner" : "") }, [
        UI.rankBadge(result.rank),
        UI.el("span", { class: "result-name", text: result.name + (result.userId === (session && session.participants.find((p) => p.isYou) || {}).userId ? T("Focus.YouSuffix") : "") }),
        UI.el("span", { class: "result-total", text: result.tasksCompleted === 1 ? T("Dash.TaskOne") : T("Dash.TasksCount", result.tasksCompleted) })
      ]));
    });
    UI.modal({
      title: T("Focus.Complete"),
      body: UI.el("div", null, [
        UI.el("p", { class: "muted small mb-4", text: T("Focus.CompletedHint") }),
        list
      ]),
      actions: [
        { label: T("Focus.OpenTasks"), className: "btn", onClick: () => { location.href = "/tasks"; } },
        { label: T("Focus.BackToDashboard"), className: "btn-primary", onClick: () => { location.href = "/dashboard"; } }
      ],
      onClose: () => { /* stay on page; session is closed */ }
    });
  }

  async function closeSession() {
    if (!session) return false;
    const ok = await UI.confirmDialog({
      title: T("Focus.EndTitle"),
      message: T("Focus.EndConfirm"),
      confirmLabel: T("Focus.EndAction")
    });
    if (!ok) return false;
    try {
      const result = await Api.post("/sessions/" + sessionId + "/close");
      session.status = "Closed";
      endButton.disabled = true;
      toggleButton.disabled = true;
      if (pollHandle) window.clearInterval(pollHandle);
      if (tickHandle) window.clearInterval(tickHandle);
      showResults(result.results || []);
      return true;
    } catch (error) {
      UI.toast(error.message, "error");
      return false;
    }
  }

  async function loadSession(showSpinner = true) {
    if (showSpinner) {
      loading.hidden = false;
      content.hidden = true;
    }
    try {
      const data = await Api.get("/sessions/" + sessionId);
      session = data;
      loading.hidden = true;
      if (session.status !== "Active") {
        content.hidden = true;
        errorBox.hidden = false;
        UI.clear(errorBox);
        errorBox.appendChild(UI.emptyState("✓", T("Focus.Ended"), T("Focus.EndedHint"), {
          label: T("Focus.GoToTasks"),
          onClick: () => location.href = "/tasks"
        }));
        return;
      }
      content.hidden = false;
      errorBox.hidden = true;
      renderBox();
      syncTimer(session.timerState);
      if (!pollHandle) {
        pollHandle = window.setInterval(refreshTimer, 5000);
        tickHandle = window.setInterval(tick, 250);
      }
    } catch (error) {
      loading.hidden = true;
      content.hidden = true;
      showError(error.message);
    }
  }

  function showError(message) {
    errorBox.hidden = false;
    UI.clear(errorBox);
    errorBox.appendChild(UI.errorBlock(message, () => loadSession(true)));
  }

  toggleButton.addEventListener("click", async () => {
    if (!timer) return;
    toggleButton.disabled = true;
    try {
      const action = timer.isPaused ? "resume" : "pause";
      const state = await Api.post("/sessions/" + sessionId + "/timer", { action });
      syncTimer(state);
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      toggleButton.disabled = false;
    }
  });

  skipButton.addEventListener("click", async () => {
    skipButton.disabled = true;
    try {
      const state = await Api.post("/sessions/" + sessionId + "/timer", { action: "skipBreak" });
      syncTimer(state);
      UI.toast(T("Focus.BreakSkipped"), "success");
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      skipButton.disabled = false;
    }
  });

  endButton.addEventListener("click", closeSession);

  addForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    if (!addTitle.value.trim()) {
      UI.showFieldError(addTitle, T("Tasks.EnterTitle"));
      return;
    }
    UI.setLoading(addSubmit, true, T("Common.Adding"));
    try {
      await Api.post("/sessions/" + sessionId + "/tasks", {
        title: addTitle.value.trim(),
        priority: addPriority.value,
        dueDate: UI.todayDate()
      });
      addTitle.value = "";
      congratsShown = false;
      await loadSession(false);
      addTitle.focus();
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      UI.setLoading(addSubmit, false);
    }
  });

  document.getElementById("refresh-session").addEventListener("click", () => loadSession(false));

  document.addEventListener("visibilitychange", () => {
    if (!document.hidden && session && session.status === "Active") refreshTimer();
  });

  async function resolveSessionFromLinks() {
    try {
      const active = await Api.get("/sessions/active");
      if (active) {
        location.replace((active.teamId ? "/session-room" : "/focus") + "?sessionId=" + active.sessionId);
        return;
      }
      const created = await Api.post("/sessions", { timerMode: "Pomodoro" });
      location.replace("/focus?sessionId=" + created.sessionId);
    } catch (error) {
      if (error.code === "solo_session_active" || error.code === "team_session_active") {
        try {
          const active = await Api.get("/sessions/active");
          if (active) {
            location.replace((active.teamId ? "/session-room" : "/focus") + "?sessionId=" + active.sessionId);
            return;
          }
        } catch {
          /* fall through */
        }
      }
      showError(error.message);
    }
  }

  if (!sessionParam) {
    resolveSessionFromLinks();
  } else if (!sessionId || Number.isNaN(sessionId)) {
    showError(T("Focus.LinkIncomplete"));
  } else {
    loadSession(true);
  }
})();
