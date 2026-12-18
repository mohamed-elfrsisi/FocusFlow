/* Session room: live timer, participant boxes, shared box, chat, host controls. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }

  const sessionId = Number(UI.getParam("sessionId"));
  const loading = document.getElementById("session-loading");
  const errorBox = document.getElementById("session-error");
  const content = document.getElementById("session-content");
  const reconnectBar = document.getElementById("reconnect-bar");
  const timerValue = document.getElementById("timer-value");
  const timerPhase = document.getElementById("timer-phase");
  const timerSub = document.getElementById("timer-sub");
  const phaseBanner = document.getElementById("phase-banner");
  const timerToggle = document.getElementById("timer-toggle");
  const skipBreak = document.getElementById("skip-break");
  const hostControls = document.getElementById("host-controls");
  const participantGrid = document.getElementById("participant-grid");
  const participantSummary = document.getElementById("participant-summary");
  const sharedCard = document.getElementById("shared-box-card");
  const sharedList = document.getElementById("shared-list");
  const sharedCount = document.getElementById("shared-count");
  const sharedForm = document.getElementById("shared-form");
  const sharedTitle = document.getElementById("shared-title");
  const sharedPriority = document.getElementById("shared-priority");
  const sharedSubmit = document.getElementById("shared-submit");
  const chatCard = document.getElementById("chat-card");
  const chatToggle = document.getElementById("chat-toggle");
  const chatList = document.getElementById("session-chat-list");
  const chatForm = document.getElementById("session-chat-form");
  const chatInput = document.getElementById("session-chat-input");
  const chatSend = document.getElementById("session-chat-send");
  const chatAttach = window.ChatAttachments ? ChatAttachments.mount(chatForm, chatInput) : null;
  const leaveButton = document.getElementById("leave-session");
  const closeButton = document.getElementById("close-session");
  const backLink = document.getElementById("back-link");
  const sessionTitle = document.getElementById("session-title");
  const sessionMeta = document.getElementById("session-meta");

  let session = null;
  let timer = null;
  let localSyncAt = 0;
  let hub = null;
  let pollHandle = null;
  let tickHandle = null;
  let refreshing = false;
  let closed = false;
  let chatLoaded = false;
  let messages = [];
  let phaseTimeout = null;

  function parseUtc(value) {
    if (!value) return new Date();
    if (/[zZ]$|[+-]\d\d:\d\d$/.test(value)) return new Date(value);
    return new Date(value + "Z");
  }

  function phaseLabel(phase) {
    return phase === "LongBreak" ? "Long break" : phase;
  }

  function me() {
    return Api.getUser() || {};
  }

  function isYou(userId) {
    return String(me().userId) === String(userId);
  }

  function activeParticipants() {
    return (session.participants || []).filter((p) => !p.leftAt);
  }

  function syncTimer(state) {
    if (!state) return;
    const previousPhase = timer && timer.phase;
    timer = state;
    localSyncAt = Date.now();
    if (previousPhase && previousPhase !== state.phase) {
      const message = state.phase === "Focus"
        ? T("Focus.BreakOver")
        : (state.phase === "LongBreak" ? T("Focus.LongBreakTime") : T("Focus.BreakTime"));
      showPhase(message);
      UI.toast(message, "info", 5000);
    }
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
    timerSub.textContent = (isNormal ? T("Focus.NormalClock") : T("Tasks.ModePomodoro")) + (timer.isPaused ? T("SR.PausedDot") : T("SR.ServerSynced"));
    const host = session && session.isHost && session.status === "Active";
    timerToggle.hidden = !host;
    skipBreak.hidden = !host || isNormal || timer.phase === "Focus";
    timerToggle.textContent = timer.isPaused ? T("Focus.Resume") : T("Focus.Pause");
    hostControls.hidden = !host;
    closeButton.hidden = !(session && session.canClose && session.status === "Active");
  }

  function showPhase(message) {
    if (!message) return;
    phaseBanner.hidden = false;
    phaseBanner.textContent = message;
    phaseBanner.classList.toggle("break", message.toLowerCase().includes("break"));
    if (phaseTimeout) window.clearTimeout(phaseTimeout);
    phaseTimeout = window.setTimeout(() => { phaseBanner.hidden = true; }, 6000);
  }

  function tick() {
    if (!timer || !session || closed) return;
    renderTimer();
    if (timer.mode === "Pomodoro" && !timer.isPaused && timer.phaseDurationSec > 0 && estimatedElapsed() >= timer.phaseDurationSec && !refreshing) {
      refreshTimer();
    }
  }

  async function refreshTimer() {
    if (!session || session.status !== "Active" || closed || refreshing) return;
    refreshing = true;
    try {
      const state = await Api.get("/sessions/" + sessionId + "/timer");
      syncTimer(state);
    } catch {
      /* the hub may have moved us on already */
    } finally {
      window.setTimeout(() => { refreshing = false; }, 700);
    }
  }

  function applySession(data, updateChat) {
    if (!data) return;
    session = data;
    loading.hidden = true;
    errorBox.hidden = true;
    if (session.status !== "Active") {
      showClosedState();
      return;
    }
    content.hidden = false;
    closed = false;
    backLink.href = session.teamId ? "/team-room?teamId=" + session.teamId : "/tasks";
    backLink.textContent = session.teamId ? T("SR.BackToTeam") : T("SR.BackToTasks");
    sessionTitle.textContent = session.teamId ? (session.teamName || T("SR.Team")) + " — " + T("Nav.Session") : T("SR.Solo");
    UI.clear(sessionMeta);
    sessionMeta.append(
      UI.el("span", { class: "chip", text: session.timerMode + " timer" }),
      UI.el("span", { class: "chip", text: session.status }),
      UI.el("span", { text: T("SR.HostPrefix") + " " + (session.hostName || "—") }),
      UI.el("span", { text: T("SR.InRoom", activeParticipants().length) })
    );
    renderParticipants();
    renderShared();
    if (session.teamId) {
      sharedCard.hidden = false;
      chatCard.hidden = false;
      chatToggle.hidden = false;
      if (!chatLoaded) loadChat();
    } else {
      sharedCard.hidden = true;
      chatCard.hidden = true;
      chatToggle.hidden = true;
      leaveButton.hidden = true;
    }
    if (session.timerState) syncTimer(session.timerState);
    if (!pollHandle) {
      pollHandle = window.setInterval(refreshTimer, 5000);
      tickHandle = window.setInterval(tick, 250);
    }
  }

  function showClosedState() {
    closed = true;
    if (pollHandle) window.clearInterval(pollHandle);
    if (tickHandle) window.clearInterval(tickHandle);
    pollHandle = null;
    tickHandle = null;
    content.hidden = true;
    errorBox.hidden = false;
    UI.clear(errorBox);
    errorBox.appendChild(UI.emptyState("✓", T("SR.Ended"), T("SR.EndedHint"), {
      label: session && session.teamId ? T("SR.BackToRoom") : T("SR.BackToTasks"),
      onClick: () => {
        location.href = session && session.teamId ? "/team-room?teamId=" + session.teamId : "/tasks";
      }
    }));
  }

  function taskControls(participant, task) {
    const checkbox = UI.el("input", { type: "checkbox", checked: task.isChecked, "aria-label": T("Dash.MarkDone", task.title) });
    if (!participant.isYou) {
      checkbox.disabled = true;
      return checkbox;
    }
    checkbox.addEventListener("change", async () => {
      checkbox.disabled = true;
      try {
        await Api.patch("/sessions/" + sessionId + "/tasks/" + task.taskId + "/check", { isChecked: checkbox.checked });
        task.isChecked = checkbox.checked;
        renderParticipants();
      } catch (error) {
        checkbox.checked = !checkbox.checked;
        checkbox.disabled = false;
        UI.toast(error.message, "error");
      }
    });
    return checkbox;
  }

  function participantBox(participant) {
    const box = UI.el("article", { class: "participant-box" + (participant.isYou ? " you" : "") });
    const head = UI.el("div", { class: "participant-head" }, [
      UI.avatarElement({ userId: participant.userId, name: participant.name, avatarUrl: participant.avatarUrl }, "avatar-sm"),
      UI.el("div", { class: "participant-name", text: participant.name + (participant.isYou ? " (you)" : "") }),
      participant.isHost ? UI.el("span", { class: "badge badge-primary", text: "Host" }) : null
    ]);
    box.appendChild(head);
    const body = UI.el("div", { class: "participant-tasks" });
    const tasks = participant.tasks || [];
    if (!tasks.length) {
      body.appendChild(UI.el("div", { class: "participant-empty", text: participant.isYou ? T("SR.BoxEmpty") : T("SR.NoTasks") }));
    } else {
      const groups = UI.groupSessionTasks(tasks);
      ["High", "Medium", "Low"].forEach((priority) => {
        const items = groups[priority];
        if (!items.length) return;
        body.appendChild(UI.el("div", { class: "mini-priority " + priority.toLowerCase(), text: T("Common.Priority." + priority) + " (" + items.length + ")" }));
        items.forEach((task) => {
          const label = UI.el("label", { class: "mini-task" + (task.isChecked ? " done" : "") }, [
            taskControls(participant, task),
            UI.el("span", { text: task.title })
          ]);
          if (participant.isYou) {
            const remove = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: "×", "aria-label": "Remove " + task.title, style: "margin-left:auto;padding:0 6px" });
            remove.addEventListener("click", (event) => {
              event.preventDefault();
              removeTask(task);
            });
            label.appendChild(remove);
          }
          body.appendChild(label);
        });
      });
    }
    box.appendChild(body);

    if (participant.isYou && session.status === "Active") {
      const input = UI.el("input", { class: "input", type: "text", maxlength: "200", placeholder: T("SR.AddToBox"), "aria-label": T("SR.AddTaskToBox") });
      const priority = UI.el("select", { class: "select", "aria-label": T("SR.Priority") }, ["High", "Medium", "Low"].map((value) =>
        UI.el("option", { value, text: T("Common.Priority." + value), selected: value === "Medium" })
      ));
      const submit = UI.el("button", { class: "btn btn-primary btn-sm", type: "submit", text: T("Common.Add") });
      const form = UI.el("form", { class: "shared-task-form" }, [input, priority, submit]);
      form.addEventListener("submit", async (event) => {
        event.preventDefault();
        if (!input.value.trim()) return;
        UI.setLoading(submit, true, "…");
        try {
          await Api.post("/sessions/" + sessionId + "/tasks", {
            title: input.value.trim(),
            priority: priority.value,
            dueDate: UI.todayDate()
          });
          input.value = "";
          await loadSession(false);
        } catch (error) {
          UI.toast(error.message, "error");
          UI.setLoading(submit, false);
        }
      });
      box.appendChild(form);
    }
    return box;
  }

  function renderParticipants() {
    UI.clear(participantGrid);
    const participants = activeParticipants().slice().sort((a, b) => {
      if (a.isYou !== b.isYou) return a.isYou ? -1 : 1;
      return new Date(a.joinedAt) - new Date(b.joinedAt);
    });
    participantSummary.textContent = participants.length + " participant" + (participants.length === 1 ? "" : "s");
    participants.forEach((participant) => participantGrid.appendChild(participantBox(participant)));
  }

  async function removeTask(task) {
    try {
      await Api.del("/sessions/" + sessionId + "/tasks/" + task.taskId);
      await loadSession(false);
    } catch (error) {
      UI.toast(error.message, "error");
    }
  }

  function renderShared() {
    const tasks = session.sharedTasks || [];
    sharedCount.textContent = String(tasks.length);
    UI.clear(sharedList);
    if (!tasks.length) {
      sharedList.appendChild(UI.el("p", { class: "small muted", text: T("SR.NoShared") }));
      return;
    }
    const groups = UI.groupTasks(tasks);
    ["High", "Medium", "Low"].forEach((priority) => {
      const items = groups[priority];
      if (!items.length) return;
      sharedList.appendChild(UI.el("div", { class: "mini-priority " + priority.toLowerCase(), text: T("Common.Priority." + priority) + " (" + items.length + ")" }));
      items.forEach((task) => {
        const checkbox = UI.el("input", { type: "checkbox", checked: task.isDone, "aria-label": T("Dash.MarkDone", task.title) });
        checkbox.addEventListener("change", async () => {
          checkbox.disabled = true;
          try {
            const updated = await Api.patch("/sessions/" + sessionId + "/shared-tasks/" + task.teamTaskId, { isDone: checkbox.checked });
            Object.assign(task, updated);
            renderShared();
          } catch (error) {
            checkbox.checked = !checkbox.checked;
            checkbox.disabled = false;
            UI.toast(error.message, "error");
          }
        });
        const remove = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: "×", "aria-label": T("Tasks.DeleteAria", task.title), style: "margin-left:auto;padding:0 6px" });
        remove.addEventListener("click", async () => {
          const ok = await UI.confirmDialog({ title: T("SR.DeleteSharedTitle"), message: T("SR.DeleteSharedConfirm", task.title), confirmLabel: T("Common.Delete") });
          if (!ok) return;
          try {
            await Api.del("/sessions/" + sessionId + "/shared-tasks/" + task.teamTaskId);
            session.sharedTasks = session.sharedTasks.filter((t) => t.teamTaskId !== task.teamTaskId);
            renderShared();
          } catch (error) {
            UI.toast(error.message, "error");
          }
        });
        sharedList.appendChild(UI.el("label", { class: "mini-task" + (task.isDone ? " done" : "") }, [
          checkbox,
          UI.el("span", { text: task.title }),
          remove
        ]));
      });
    });
  }

  function addMessage(message, scroll = true) {
    if (!message || messages.some((m) => m.messageId === message.messageId)) return;
    messages.push(message);
    messages.sort((a, b) => a.messageId - b.messageId);
    renderChat();
    if (scroll) chatList.scrollTop = chatList.scrollHeight;
  }

  function renderChat() {
    UI.clear(chatList);
    if (!messages.length) {
      chatList.appendChild(UI.el("div", { class: "empty", style: "padding:20px 8px" }, [
        UI.el("p", { class: "small muted", text: T("SR.NoMessages") })
      ]));
      return;
    }
    messages.forEach((message) => {
      const mine = isYou(message.senderId);
      chatList.appendChild(UI.el("div", { class: "chat-msg" + (mine ? " mine" : "") }, [
        UI.el("div", { class: "chat-meta" }, [
          UI.el("span", { class: "strong", text: mine ? T("Dm.You") : message.senderName }),
          UI.el("span", { text: UI.formatTime(message.sentAt) })
        ]),
        UI.el("div", { class: "chat-bubble" }, [
          message.content ? UI.el("div", { text: message.content }) : null,
          window.ChatAttachments ? ChatAttachments.render(message) : null
        ])
      ]));
    });
  }

  async function loadChat() {
    if (!session || !session.teamId || chatLoaded) return;
    chatLoaded = true;
    try {
      messages = await Api.get("/teams/" + session.teamId + "/messages?limit=50");
      renderChat();
      chatList.scrollTop = chatList.scrollHeight;
    } catch (error) {
      chatLoaded = false;
      UI.clear(chatList);
      chatList.appendChild(UI.errorBlock(error.message, loadChat));
    }
  }

  async function loadSession(showSpinner) {
    if (showSpinner) {
      loading.hidden = false;
      content.hidden = true;
    }
    try {
      const data = await Api.get("/sessions/" + sessionId);
      applySession(data, true);
    } catch (error) {
      loading.hidden = true;
      content.hidden = true;
      errorBox.hidden = false;
      UI.clear(errorBox);
      errorBox.appendChild(UI.errorBlock(error.message, () => loadSession(true)));
    }
  }

  function showResults(results) {
    if (!results) return;
    const list = UI.el("div", { class: "results-list" });
    results.slice().sort((a, b) => a.rank - b.rank || String(a.userId).localeCompare(String(b.userId))).forEach((result) => {
      list.appendChild(UI.el("div", { class: "result-row" + (result.rank === 1 ? " winner" : "") }, [
        UI.rankBadge(result.rank),
        UI.el("span", { class: "result-name", text: result.name + (isYou(result.userId) ? " (you)" : "") }),
        UI.el("span", { class: "result-total", text: result.tasksCompleted + (result.tasksCompleted === 1 ? " task" : " tasks") })
      ]));
    });
    UI.modal({
      title: T("SR.Results"),
      body: UI.el("div", null, [
        UI.el("p", { class: "small muted mb-4", text: T("SR.ResultsHint") }),
        list
      ]),
      actions: [
        { label: T("SR.Dashboard"), className: "btn", onClick: () => { location.href = "/dashboard"; } },
        { label: session && session.teamId ? T("SR.BackToRoom") : T("SR.BackToTasks"), className: "btn-primary", onClick: () => {
          location.href = session && session.teamId ? "/team-room?teamId=" + session.teamId : "/tasks";
        } }
      ]
    });
  }

  async function closeSession() {
    if (!session || !session.canClose) return;
    const ok = await UI.confirmDialog({
      title: T("SR.CloseTitle"),
      message: T("SR.CloseConfirm"),
      confirmLabel: T("SR.CloseAction")
    });
    if (!ok) return;
    closeButton.disabled = true;
    try {
      const result = await Api.post("/sessions/" + sessionId + "/close");
      closed = true;
      session.status = "Closed";
      if (pollHandle) window.clearInterval(pollHandle);
      if (tickHandle) window.clearInterval(tickHandle);
      pollHandle = null;
      tickHandle = null;
      showResults(result.results || []);
    } catch (error) {
      closeButton.disabled = false;
      UI.toast(error.message, "error");
    }
  }

  async function sendChat(event) {
    event.preventDefault();
    const content = chatInput.value.trim();
    const file = chatAttach ? chatAttach.file() : null;
    if (!content && !file) return;
    UI.setLoading(chatSend, true, "…");
    try {
      const attachment = file ? await ChatAttachments.upload(file) : null;
      const body = { content };
      if (attachment) {
        body.attachmentUrl = attachment.url;
        body.attachmentName = attachment.name;
        body.attachmentKind = attachment.kind;
      }
      const message = await Api.post("/sessions/" + sessionId + "/messages", body);
      if (chatAttach) chatAttach.clear();
      addMessage(message);
      chatInput.value = "";
      chatInput.focus();
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      UI.setLoading(chatSend, false);
    }
  }

  function connectHub() {
    if (typeof signalR === "undefined") {
      document.getElementById("chat-live").hidden = true;
      return;
    }
    hub = new signalR.HubConnectionBuilder()
      .withUrl("/hubs/session")
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    hub.on("RoomState", (state) => applySession(state, true));
    hub.on("ParticipantJoined", () => loadSession(false));
    hub.on("ParticipantLeft", () => loadSession(false));
    hub.on("BoxChanged", () => loadSession(false));
    hub.on("SharedBoxChanged", (tasks) => {
      if (!session) return;
      session.sharedTasks = tasks || [];
      renderShared();
    });
    hub.on("TimerState", (state) => syncTimer(state));
    hub.on("PhaseChanged", (payload) => {
      if (payload) {
        showPhase(payload.message || phaseLabel(payload.phase));
        UI.toast(payload.message || phaseLabel(payload.phase), "info", 5000);
      }
    });
    hub.on("HostChanged", async (userId) => {
      await loadSession(false);
      const newHost = session && (session.participants || []).find((p) => p.userId === userId);
      UI.toast(T("SR.NowHost", newHost ? newHost.name : T("SR.Participant")), "info");
    });
    hub.on("SessionClosed", (payload) => {
      if (closed) return;
      closed = true;
      session.status = "Closed";
      if (pollHandle) window.clearInterval(pollHandle);
      if (tickHandle) window.clearInterval(tickHandle);
      showResults(payload && payload.results ? payload.results : []);
    });
    hub.on("MessageReceived", (message) => addMessage(message));
    hub.onreconnecting(() => { reconnectBar.classList.add("show"); });
    hub.onreconnected(async () => {
      reconnectBar.classList.remove("show");
      await loadSession(false);
      try { await hub.invoke("EnterSession", sessionId); } catch { /* retry on next reconnect */ }
    });

    hub.start()
      .then(async () => {
        try {
          await hub.invoke("EnterSession", sessionId);
        } catch (error) {
          UI.toast(T("SR.CouldNotJoin"), "error");
        }
      })
      .catch(() => {
        reconnectBar.classList.add("show");
        document.getElementById("chat-live").hidden = true;
      });
  }

  timerToggle.addEventListener("click", async () => {
    if (!timer) return;
    timerToggle.disabled = true;
    try {
      const state = await Api.post("/sessions/" + sessionId + "/timer", { action: timer.isPaused ? "resume" : "pause" });
      syncTimer(state);
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      timerToggle.disabled = false;
    }
  });

  skipBreak.addEventListener("click", async () => {
    skipBreak.disabled = true;
    try {
      const state = await Api.post("/sessions/" + sessionId + "/timer", { action: "skipBreak" });
      syncTimer(state);
      showPhase(T("Focus.BreakSkipped"));
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      skipBreak.disabled = false;
    }
  });

  closeButton.addEventListener("click", closeSession);

  leaveButton.addEventListener("click", async () => {
    const ok = await UI.confirmDialog({
      title: T("SR.LeaveTitle"),
      message: "The session keeps running for everyone else. You can re-enter from the team room.",
      confirmLabel: T("SR.LeaveAction")
    });
    if (!ok) return;
    try {
      if (hub && hub.state === signalR.HubConnectionState.Connected) {
        try { await hub.invoke("LeaveSession", sessionId); } catch { /* REST fallback */ }
      }
      await Api.post("/sessions/" + sessionId + "/leave");
      location.href = session.teamId ? "/team-room?teamId=" + session.teamId : "/tasks";
    } catch (error) {
      UI.toast(error.message, "error");
    }
  });

  sharedForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    if (!sharedTitle.value.trim()) {
      UI.showFieldError(sharedTitle, "Enter a task title.");
      return;
    }
    UI.setLoading(sharedSubmit, true, T("Common.Adding"));
    try {
      await Api.post("/sessions/" + sessionId + "/shared-tasks", {
        title: sharedTitle.value.trim(),
        priority: sharedPriority.value
      });
      sharedTitle.value = "";
      await loadSession(false);
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      UI.setLoading(sharedSubmit, false);
    }
  });

  chatForm.addEventListener("submit", sendChat);

  chatToggle.addEventListener("click", () => {
    const hidden = chatCard.hidden;
    chatCard.hidden = !hidden;
    chatToggle.textContent = hidden ? T("SR.HideChat") : T("SR.ShowChat");
    chatToggle.setAttribute("aria-expanded", hidden ? "true" : "false");
  });

  document.addEventListener("visibilitychange", () => {
    if (!document.hidden && session && session.status === "Active" && !closed) refreshTimer();
  });

  if (!sessionId || Number.isNaN(sessionId)) {
    loading.hidden = true;
    errorBox.hidden = false;
    errorBox.appendChild(UI.errorBlock(T("SR.LinkIncomplete"), () => location.href = "/teams"));
  } else {
    connectHub();
    loadSession(true);
  }
})();
