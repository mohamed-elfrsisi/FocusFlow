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
  const heroEl = document.getElementById("session-hero");
  const heroLive = document.getElementById("hero-live");
  const heroMode = document.getElementById("hero-mode");
  const heroPhase = document.getElementById("hero-phase");
  const heroPhaseSub = document.getElementById("hero-phase-sub");
  const heroAvatars = document.getElementById("hero-avatars");
  const heroCount = document.getElementById("hero-count");
  const heroProgress = document.getElementById("hero-progress");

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
  let timerSeen = false;

  function parseUtc(value) {
    if (!value) return new Date();
    if (/[zZ]$|[+-]\d\d:\d\d$/.test(value)) return new Date(value);
    return new Date(value + "Z");
  }

  function phaseLabel(phase) {
    if (phase === "LongBreak") return T("SR.PhaseLongBreak");
    if (phase === "Break") return T("SR.PhaseBreak");
    return T("SR.PhaseFocus");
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

  /** The host's display name, from whichever source the payload carries. */
  function hostDisplayName() {
    if (!session) return "";
    if (session.hostName) return session.hostName;
    const person = (session.participants || []).find((p) => String(p.userId) === String(session.hostUserId));
    if (person) return person.name;
    return session.startedByName || "";
  }

  function participantName(userId) {
    if (!userId) return "";
    if (isYou(userId)) return T("SR.You");
    const person = (session && session.participants || []).find((p) => String(p.userId) === String(userId));
    return person ? person.name : T("SR.Participant");
  }

  /** Tell the room who touched the timer, whoever did it. */
  function announceTimerAction(state) {
    if (!state || !state.lastActionByUserId || isYou(state.lastActionByUserId)) return;
    const name = participantName(state.lastActionByUserId);
    const key = state.lastAction === "pause"
      ? "SR.TimerPausedBy"
      : (state.lastAction === "resume" ? "SR.TimerResumedBy" : "SR.TimerSkippedBy");
    const message = T(key, name);
    showPhase(message, false);
    UI.toast(message, "info", 5000);
  }

  function syncTimer(state) {
    if (!state) return;
    const previousPhase = timer && timer.phase;
    const previousActionAt = timer && timer.lastActionAt;
    timer = state;
    localSyncAt = Date.now();
    if (previousPhase && previousPhase !== state.phase) {
      const message = state.phase === "Focus"
        ? T("Focus.BreakOver")
        : (state.phase === "LongBreak" ? T("Focus.LongBreakTime") : T("Focus.BreakTime"));
      showPhase(message, state.phase !== "Focus");
      UI.toast(message, "info", 5000);
    } else if (timerSeen && state.lastActionAt && state.lastActionAt !== previousActionAt) {
      announceTimerAction(state);
    }
    timerSeen = true;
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
    const progress = !isNormal && total ? Math.min(100, elapsed / total * 100) : 0;
    UI.setTimerProgress(timerValue.closest(".timer-card"), progress);
    timerValue.textContent = UI.formatDuration(isNormal ? elapsed : remaining);
    timerPhase.textContent = phaseLabel(timer.phase);
    const pausedBy = timer.isPaused ? participantName(timer.lastActionByUserId) : "";
    timerSub.textContent = timer.isPaused
      ? (pausedBy ? T("SR.PausedBy", pausedBy) : T("SR.PausedDot"))
      : T("SR.ServerSynced");
    const live = !!(session && session.status === "Active");
    timerToggle.hidden = !live;
    skipBreak.hidden = !live || isNormal || timer.phase === "Focus";
    timerToggle.textContent = timer.isPaused ? T("Focus.Resume") : T("Focus.Pause");
    hostControls.hidden = !live;
    closeButton.hidden = !(session && session.canClose && session.status === "Active");
    updateHeroProgress(progress);
  }

  /* ------------------------------------------------------------ hero banner */
  function renderHero() {
    if (!session || !heroEl) return;
    const live = session.status === "Active";
    heroEl.classList.toggle("ended", !live);
    heroLive.textContent = live ? T("SR.HeroLive") : T("SR.HeroEnded");
    heroMode.textContent = session.timerMode === "Normal" ? T("TR.ModeNormal") : T("TR.ModePomodoro");
    const pausedBy = timer && timer.isPaused ? participantName(timer.lastActionByUserId) : "";
    heroPhase.textContent = timer && timer.isPaused ? T("SR.Paused") : phaseLabel(timer ? timer.phase : "Focus");
    heroPhaseSub.textContent = pausedBy
      ? T("SR.PausedBy", pausedBy)
      : (session.timerMode === "Normal" ? T("SR.TimerAnyoneNormal") : T("SR.TimerAnyone"));
    renderHeroPeople();
    updateHeroProgress(null);
  }

  function renderHeroPeople() {
    if (!heroAvatars) return;
    UI.clear(heroAvatars);
    const people = activeParticipants();
    people.slice(0, 4).forEach((person) => {
      heroAvatars.appendChild(UI.avatarElement({ userId: person.userId, name: person.name, avatarUrl: person.avatarUrl }, "avatar-xs"));
    });
    if (people.length > 4) {
      heroAvatars.appendChild(UI.el("span", { class: "session-hero-more", text: "+" + (people.length - 4) }));
    }
    heroCount.textContent = T("SR.InRoom", people.length);
  }

  function updateHeroProgress(value) {
    if (!heroProgress) return;
    let percent = value;
    if (percent === null || percent === undefined) {
      const total = timer ? timer.phaseDurationSec || 0 : 0;
      percent = timer && timer.mode !== "Normal" && total ? Math.min(100, estimatedElapsed() / total * 100) : 0;
    }
    heroProgress.style.width = percent.toFixed(2) + "%";
  }

  function showPhase(message, isBreak) {
    if (!message) return;
    phaseBanner.hidden = false;
    phaseBanner.textContent = message;
    phaseBanner.classList.toggle("break", !!isBreak);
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
    sessionTitle.textContent = session.teamId ? (session.teamName || T("SR.Team")) : T("SR.Solo");
    UI.clear(sessionMeta);
    sessionMeta.appendChild(UI.el("span", { class: "chip", text: session.status === "Active" ? T("SR.HeroLive") : T("SR.HeroEnded") }));
    const hostLabel = hostDisplayName();
    if (hostLabel) {
      sessionMeta.appendChild(UI.el("span", { class: "chip", text: T("SR.HostPrefix") + " " + hostLabel }));
    }
    sessionMeta.appendChild(UI.el("span", { class: "chip", text: T("SR.InRoom", activeParticipants().length) }));
    renderParticipants();
    renderHero();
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
    if (!participant.isYou || task.assignmentStatus === "Pending") {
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

  function priorityOptions(selected) {
    return ["High", "Medium", "Low"].map((value) =>
      UI.el("option", { value, text: T("Common.Priority." + value), selected: value === selected })
    );
  }

  async function respondToTask(task, action, button, priority) {
    UI.setLoading(button, true, "…");
    try {
      await Api.post("/sessions/" + sessionId + "/tasks/" + task.taskId + "/respond", { action, priority: priority || null });
      UI.toast(action === "accept" ? T("SR.TaskAccepted") : T("SR.TaskRejected"), "success");
      await loadSession(false);
    } catch (error) {
      UI.toast(error.message, "error");
      UI.setLoading(button, false);
    }
  }

  /** Chips and buttons that belong to an assigned task, shown under its title. */
  function assignmentMeta(participant, task) {
    if (!task.assignmentStatus) return null;
    const meta = UI.el("div", { class: "mini-task-meta" });
    const state = String(task.assignmentStatus).toLowerCase();
    const label = task.assignmentStatus === "Pending"
      ? (participant.isYou ? T("SR.AssignmentPending") : T("SR.WaitingAnswer", participant.name))
      : (task.assignmentStatus === "Accepted" ? T("SR.AssignmentAccepted") : T("SR.AssignmentRejected"));
    const chip = UI.el("span", { class: "assign-chip " + state, text: label });
    if (task.assignedByName) chip.title = T("SR.AssignedBy", task.assignedByName);
    meta.appendChild(chip);
    if (task.ownerPriority && task.ownerPriority !== task.priority) {
      meta.appendChild(UI.el("span", { class: "assign-chip owner", text: T("SR.OwnerPriority", T("Common.Priority." + task.ownerPriority)) }));
    }

    if (participant.isYou && task.assignmentStatus === "Pending") {
      const priority = UI.el("select", { class: "select assign-priority", "aria-label": T("SR.MyPriority"), title: T("SR.MyPriority") },
        priorityOptions(task.priority || "Medium"));
      priority.addEventListener("click", (event) => event.preventDefault());
      const accept = UI.el("button", { class: "btn btn-primary btn-sm", type: "button", text: T("SR.AcceptTask") });
      accept.addEventListener("click", (event) => {
        event.preventDefault();
        respondToTask(task, "accept", accept, priority.value);
      });
      const reject = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: T("SR.RejectTask") });
      reject.addEventListener("click", (event) => {
        event.preventDefault();
        respondToTask(task, "reject", reject);
      });
      meta.appendChild(UI.el("span", { class: "assign-actions" }, [priority, accept, reject]));
    }

    if (participant.isYou && task.assignmentStatus === "Accepted") {
      const select = UI.el("select", { class: "select assign-priority", "aria-label": T("SR.MyPriority"), title: T("SR.MyPriority") },
        priorityOptions(task.memberPriority || task.priority));
      select.addEventListener("click", (event) => event.preventDefault());
      select.addEventListener("change", async () => {
        select.disabled = true;
        try {
          await Api.patch("/sessions/" + sessionId + "/tasks/" + task.taskId + "/my-priority", { priority: select.value });
          UI.toast(T("SR.PrioritySaved"), "success");
          await loadSession(false);
        } catch (error) {
          UI.toast(error.message, "error");
          select.disabled = false;
        }
      });
      meta.appendChild(select);
    }

    return meta;
  }

  /** Owner or host: drop a task into this participant's box. */
  function assignForm(participant) {
    if (!(session.isHost || session.isOwner) || participant.isYou || session.status !== "Active" || !session.teamId) return null;
    const input = UI.el("input", {
      class: "input",
      type: "text",
      maxlength: "200",
      placeholder: T("SR.AssignTask"),
      "aria-label": T("SR.AssignTo", participant.name)
    });
    const priority = UI.el("select", { class: "select", "aria-label": T("SR.Priority") }, priorityOptions("Medium"));
    const submit = UI.el("button", { class: "btn btn-primary btn-sm", type: "submit", text: T("SR.AssignAction") });
    const form = UI.el("form", { class: "assign-form" }, [input, priority, submit]);
    form.addEventListener("submit", async (event) => {
      event.preventDefault();
      const title = input.value.trim();
      if (!title) {
        UI.showFieldError(input, T("SR.EnterTitle"));
        return;
      }
      UI.setLoading(submit, true, "…");
      try {
        await Api.post("/sessions/" + sessionId + "/tasks/assign", {
          assigneeUserId: participant.userId,
          title,
          priority: priority.value
        });
        input.value = "";
        UI.clearFieldErrors(form);
        UI.toast(T("SR.TaskAssigned", participant.name), "success");
        await loadSession(false);
      } catch (error) {
        UI.toast(error.message, "error");
        UI.setLoading(submit, false);
      }
    });
    return UI.el("div", { class: "participant-assign" }, [form]);
  }

  function participantBox(participant) {
    const box = UI.el("article", { class: "participant-box" + (participant.isYou ? " you" : "") });
    const nameLink = UI.el("a", {
      class: "participant-name participant-name-link",
      href: "/meeting-person?sessionId=" + sessionId + "&userId=" + encodeURIComponent(participant.userId),
      text: participant.name + (participant.isYou ? " (" + T("SR.You") + ")" : "")
    });
    nameLink.title = T("SR.OpenPersonPage");
    const openPage = UI.el("a", {
      class: "btn btn-ghost btn-sm participant-open",
      href: "/meeting-person?sessionId=" + sessionId + "&userId=" + encodeURIComponent(participant.userId),
      text: "↗",
      "aria-label": T("SR.OpenPersonPage"),
      title: T("SR.OpenPersonPage")
    });
    const head = UI.el("div", { class: "participant-head" }, [
      UI.avatarElement({ userId: participant.userId, name: participant.name, avatarUrl: participant.avatarUrl }, "avatar-sm"),
      nameLink,
      participant.isHost ? UI.el("span", { class: "badge badge-primary", text: T("SR.HostBadge") }) : null,
      openPage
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
          const meta = assignmentMeta(participant, task);
          const row = UI.el(meta ? "div" : "label", { class: "mini-task" + (task.isChecked ? " done" : "") + (meta ? " assigned" : "") });
          const head = meta ? UI.el("label", { class: "mini-task-main" }) : row;
          head.appendChild(taskControls(participant, task));
          head.appendChild(UI.el("span", { text: task.title }));
          if (participant.isYou && !task.assignmentStatus) {
            const remove = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: "×", "aria-label": "Remove " + task.title, style: "margin-left:auto;padding:0 6px" });
            remove.addEventListener("click", (event) => {
              event.preventDefault();
              removeTask(task);
            });
            head.appendChild(remove);
          }
          if (meta) {
            row.appendChild(head);
            row.appendChild(meta);
          }
          body.appendChild(row);
        });
      });
    }
    box.appendChild(body);

    if (participant.isYou && session.status === "Active") {
      const cam = UI.el("a", {
        class: "btn btn-sm participant-camera-btn",
        href: "/meeting-person?sessionId=" + sessionId + "&userId=" + encodeURIComponent(participant.userId),
        text: T("SR.OpenCamera")
      });
      box.appendChild(UI.el("div", { class: "participant-camera-row" }, [cam]));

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

    const assign = assignForm(participant);
    if (assign) box.appendChild(assign);
    return box;
  }

  function renderParticipants() {
    UI.clear(participantGrid);
    const participants = activeParticipants().slice().sort((a, b) => {
      if (a.isYou !== b.isYou) return a.isYou ? -1 : 1;
      return new Date(a.joinedAt) - new Date(b.joinedAt);
    });
    participantSummary.textContent = participants.length === 1
      ? T("SR.ParticipantsOne")
      : T("SR.ParticipantsMany", participants.length);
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
        showPhase(payload.message || phaseLabel(payload.phase), payload.phase && payload.phase !== "Focus");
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
      showPhase(T("Focus.BreakSkipped"), false);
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
