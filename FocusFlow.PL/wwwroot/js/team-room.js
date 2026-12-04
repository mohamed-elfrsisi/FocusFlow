/* Team room: members, leaderboard, chat, shared tasks, owner controls. */
(function () {
  "use strict";

  const teamId = Number(UI.getParam("teamId"));
  const loading = document.getElementById("room-loading");
  const errorBox = document.getElementById("room-error");
  const content = document.getElementById("room-content");
  const nameEl = document.getElementById("team-name");
  const metaEl = document.getElementById("team-meta");
  const membersEl = document.getElementById("members-list");
  const memberCount = document.getElementById("member-count");
  const lastWinner = document.getElementById("last-winner");
  const ownerPanel = document.getElementById("owner-panel");
  const activeBanner = document.getElementById("active-banner");
  const requestBanner = document.getElementById("request-banner");
  const enterSession = document.getElementById("enter-session");
  const startSession = document.getElementById("start-session");
  const leaveButton = document.getElementById("leave-team");
  const chatList = document.getElementById("chat-list");
  const chatForm = document.getElementById("chat-form");
  const chatInput = document.getElementById("chat-input");
  const chatSend = document.getElementById("chat-send");
  const sharedTasksEl = document.getElementById("shared-tasks");
  const sharedCount = document.getElementById("shared-count");
  const sharedForm = document.getElementById("shared-task-form");
  const sharedTitle = document.getElementById("shared-title");
  const sharedPriority = document.getElementById("shared-priority");

  let room = null;
  let messages = [];
  let requests = [];
  let sharedTasks = [];
  let hub = null;

  function currentUser() {
    return Api.getUser() || {};
  }

  function isYou(userId) {
    const user = currentUser();
    return String(user.userId) === String(userId);
  }

  function renderHeader() {
    nameEl.textContent = room.teamName;
    UI.clear(metaEl);
    metaEl.appendChild(UI.el("span", { class: "chip", text: room.studyMode + " mode" }));
    metaEl.appendChild(UI.el("span", { class: "chip", text: room.accessMode + " access" }));
    metaEl.appendChild(UI.el("span", { class: "badge " + (room.role === "Owner" ? "badge-primary" : ""), text: room.role }));
    metaEl.appendChild(UI.el("span", { class: "small muted", text: room.memberCount + (room.memberCount === 1 ? " member" : " members") }));
    document.title = room.teamName + " — Focus Flow";

    if (room.activeSession) {
      enterSession.hidden = false;
      enterSession.href = "session-room.html?sessionId=" + room.activeSession.sessionId;
      startSession.hidden = true;
      activeBanner.hidden = false;
      UI.clear(activeBanner);
      activeBanner.append(
        UI.el("span", { text: room.activeSession.startedByName + " started a " + room.activeSession.timerMode.toLowerCase() + " session." }),
        (() => {
          const link = UI.el("a", { class: "btn btn-sm btn-primary", href: "session-room.html?sessionId=" + room.activeSession.sessionId, text: "Enter session" });
          return link;
        })()
      );
    } else {
      enterSession.hidden = true;
      startSession.hidden = false;
      activeBanner.hidden = true;
    }
  }

  function renderMembers() {
    UI.clear(membersEl);
    memberCount.textContent = String(room.memberCount);
    room.members.forEach((member) => {
      const name = UI.el("div", { class: "member-name" }, [
        UI.el("span", { text: member.name }),
        isYou(member.userId) ? UI.el("span", { class: "you-tag", text: "you" }) : null,
        member.role === "Owner" ? UI.el("span", { class: "badge badge-primary", text: "Owner" }) : null
      ]);
      membersEl.appendChild(UI.el("div", { class: "member-row" }, [
        UI.avatarElement({ userId: member.userId, name: member.name, avatarUrl: member.avatarUrl }, "avatar-sm"),
        UI.rankBadge(member.rank),
        UI.el("div", { class: "member-main" }, [
          name,
          UI.el("div", { class: "member-sub", text: member.totalCompleted + (member.totalCompleted === 1 ? " task completed" : " tasks completed") })
        ]),
        UI.el("div", { class: "member-total", text: String(member.totalCompleted) })
      ]));
    });

    if (room.lastSessionWinner) {
      lastWinner.hidden = false;
      UI.clear(lastWinner);
      lastWinner.append(
        UI.el("span", { "aria-hidden": "true", text: "★" }),
        UI.el("span", { text: "Last session winner: " + room.lastSessionWinner.name + " (" + room.lastSessionWinner.tasksCompleted + ")" })
      );
    } else {
      lastWinner.hidden = true;
    }
  }

  function renderOwnerPanel() {
    UI.clear(ownerPanel);
    if (!room.isOwner) return;
    const panel = UI.el("div", { class: "owner-panel" });
    panel.appendChild(UI.el("h3", { text: "Owner controls" }));

    const linkRow = UI.el("div", { class: "invite-link-row" });
    const linkInput = UI.el("input", { class: "input", type: "text", readonly: true, value: room.inviteLink || "", "aria-label": "Invite link" });
    const copy = UI.el("button", { class: "btn btn-sm", type: "button", text: "Copy link" });
    copy.addEventListener("click", async () => {
      try {
        await navigator.clipboard.writeText(room.inviteLink || "");
        UI.toast("Invite link copied.", "success");
      } catch {
        linkInput.select();
        document.execCommand("copy");
        UI.toast("Invite link copied.", "success");
      }
    });
    linkRow.append(linkInput, copy);
    panel.appendChild(linkRow);

    panel.appendChild(UI.el("div", { class: "section-label", text: "Access" }));
    const toggle = UI.el("div", { class: "access-toggle" });
    ["Open", "Closed"].forEach((mode) => {
      const option = UI.el("button", {
        class: "access-option" + (room.accessMode === mode ? " active" : ""),
        type: "button",
        text: mode
      });
      option.addEventListener("click", async () => {
        if (room.accessMode === mode) return;
        try {
          await Api.put("/teams/" + teamId + "/access", { accessMode: mode });
          room.accessMode = mode;
          renderHeader();
          renderOwnerPanel();
          UI.toast("Access set to " + mode + ".", "success");
        } catch (error) {
          UI.toast(error.message, "error");
        }
      });
      toggle.appendChild(option);
    });
    panel.appendChild(toggle);
    panel.appendChild(UI.el("p", { class: "small muted", text: room.accessMode === "Open" ? "Anyone with the invite link can join immediately." : "People with the link send a request that you approve." }));

    panel.appendChild(UI.el("div", { class: "section-label", text: "Pending requests" + (requests.length ? " (" + requests.length + ")" : "") }));
    if (!requests.length) {
      panel.appendChild(UI.el("p", { class: "small muted", text: "No pending requests." }));
    } else {
      requests.forEach((request) => {
        const accept = UI.el("button", { class: "btn btn-sm btn-primary", type: "button", text: "Accept" });
        accept.addEventListener("click", () => decideRequest(request, true, accept));
        const reject = UI.el("button", { class: "btn btn-sm btn-ghost", type: "button", text: "Reject" });
        reject.addEventListener("click", () => decideRequest(request, false, reject));
        panel.appendChild(UI.el("div", { class: "request-row" }, [
          UI.el("div", { class: "request-main" }, [
            UI.el("div", { class: "request-name", text: request.name }),
            UI.el("div", { class: "small muted", text: request.source === "Link" ? "Via invite link" : "Via search" })
          ]),
          UI.el("div", { class: "request-actions" }, [accept, reject])
        ]));
      });
    }

    ownerPanel.appendChild(panel);
  }

  async function decideRequest(request, accept, button) {
    UI.setLoading(button, true, "…");
    try {
      if (accept) {
        await Api.post("/teams/" + teamId + "/requests/" + request.invitationId + "/accept");
        UI.toast(request.name + " joined the team.", "success");
      } else {
        await Api.post("/teams/" + teamId + "/requests/" + request.invitationId + "/reject");
        UI.toast("Request rejected.", "success");
      }
      await Promise.all([loadRoom(false), loadRequests()]);
    } catch (error) {
      UI.toast(error.message, "error");
      UI.setLoading(button, false);
    }
  }

  function renderSharedTasks() {
    UI.clear(sharedTasksEl);
    const tasks = sharedTasks || [];
    sharedCount.textContent = String(tasks.length);
    if (!tasks.length) {
      sharedTasksEl.appendChild(UI.emptyState("▤", "No shared tasks", "Add the first thing the team should finish together."));
      return;
    }
    const groups = UI.groupTasks(tasks);
    ["High", "Medium", "Low"].forEach((priority) => {
      const items = groups[priority];
      if (!items.length) return;
      sharedTasksEl.appendChild(UI.el("div", { class: "mini-priority " + priority.toLowerCase(), text: priority + " (" + items.length + ")" }));
      items.forEach((task) => {
        const checkbox = UI.el("input", { type: "checkbox", checked: task.isDone, "aria-label": "Mark " + task.title + " done" });
        checkbox.addEventListener("change", async () => {
          checkbox.disabled = true;
          try {
            const updated = await Api.patch("/teams/" + teamId + "/tasks/" + task.teamTaskId, { isDone: checkbox.checked });
            Object.assign(task, updated);
            renderSharedTasks();
          } catch (error) {
            checkbox.checked = !checkbox.checked;
            checkbox.disabled = false;
            UI.toast(error.message, "error");
          }
        });
        const edit = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: "Edit", "aria-label": "Edit " + task.title });
        edit.addEventListener("click", () => editSharedTask(task));
        const remove = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: "×", "aria-label": "Delete " + task.title });
        remove.addEventListener("click", () => deleteSharedTask(task));
        sharedTasksEl.appendChild(UI.el("label", { class: "mini-task" + (task.isDone ? " done" : "") }, [
          checkbox,
          UI.el("span", { text: task.title }),
          UI.el("span", { class: "task-actions", style: "margin-left:auto" }, [edit, remove])
        ]));
      });
    });
  }

  function editSharedTask(task) {
    const title = UI.el("input", { class: "input", type: "text", value: task.title, maxlength: "200" });
    const priority = UI.el("select", { class: "select" }, ["High", "Medium", "Low"].map((value) =>
      UI.el("option", { value, text: value, selected: value === task.priority })
    ));
    UI.modal({
      title: "Edit shared task",
      body: UI.el("form", null, [UI.field("Title", title), UI.field("Priority", priority)]),
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Save",
          className: "btn-primary",
          onClick: async ({ button }) => {
            if (!title.value.trim()) {
              UI.showFieldError(title, "Enter a title.");
              return false;
            }
            UI.setLoading(button, true, "Saving…");
            try {
              await Api.patch("/teams/" + teamId + "/tasks/" + task.teamTaskId, {
                title: title.value.trim(),
                priority: priority.value
              });
              await loadRoom(false);
              UI.toast("Shared task updated.", "success");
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

  async function deleteSharedTask(task) {
    const ok = await UI.confirmDialog({
      title: "Delete shared task?",
      message: "“" + task.title + "” will be removed for everyone in the team.",
      confirmLabel: "Delete task"
    });
    if (!ok) return;
    try {
      await Api.del("/teams/" + teamId + "/tasks/" + task.teamTaskId);
      await loadRoom(false);
      UI.toast("Shared task deleted.", "success");
    } catch (error) {
      UI.toast(error.message, "error");
    }
  }

  function addMessage(message, scroll = true) {
    if (!message || messages.some((m) => m.messageId === message.messageId)) return;
    messages.push(message);
    messages.sort((a, b) => a.messageId - b.messageId);
    renderMessages();
    if (scroll) scrollChat();
  }

  function renderMessages() {
    UI.clear(chatList);
    if (!messages.length) {
      chatList.appendChild(UI.el("div", { class: "empty", style: "padding:24px 8px" }, [
        UI.el("p", { class: "small muted", text: "No messages yet. Say hello to your team." })
      ]));
      return;
    }
    messages.forEach((message) => {
      const mine = isYou(message.senderId);
      chatList.appendChild(UI.el("div", { class: "chat-msg" + (mine ? " mine" : "") }, [
        UI.el("div", { class: "chat-meta" }, [
          UI.el("span", { class: "strong", text: mine ? "You" : message.senderName }),
          UI.el("span", { text: UI.formatTime(message.sentAt) })
        ]),
        UI.el("div", { class: "chat-bubble", text: message.content })
      ]));
    });
  }

  function scrollChat() {
    chatList.scrollTop = chatList.scrollHeight;
  }

  async function loadMessages() {
    try {
      messages = await Api.get("/teams/" + teamId + "/messages?limit=50");
      renderMessages();
      scrollChat();
    } catch (error) {
      UI.clear(chatList);
      chatList.appendChild(UI.errorBlock(error.message, loadMessages));
    }
  }

  async function loadRequests() {
    if (!room || !room.isOwner) return;
    try {
      requests = await Api.get("/teams/" + teamId + "/requests");
      renderOwnerPanel();
      if (requests.length) {
        requestBanner.hidden = false;
        UI.clear(requestBanner);
        requestBanner.append(
          UI.el("span", { text: requests.length + (requests.length === 1 ? " person is" : " people are") + " waiting to join your team." }),
          (() => {
            const button = UI.el("button", { class: "btn btn-sm", type: "button", text: "Review requests" });
            button.addEventListener("click", () => ownerPanel.scrollIntoView({ behavior: "smooth", block: "center" }));
            return button;
          })()
        );
      } else {
        requestBanner.hidden = true;
      }
    } catch {
      /* owner panel still works */
    }
  }

  async function loadSharedTasks(quiet) {
    try {
      sharedTasks = await Api.get("/teams/" + teamId + "/tasks");
      renderSharedTasks();
    } catch (error) {
      if (quiet) return;
      UI.clear(sharedTasksEl);
      sharedTasksEl.appendChild(UI.errorBlock(error.message, () => loadSharedTasks(false)));
    }
  }

  async function loadRoom(showSpinner) {
    if (showSpinner) {
      loading.hidden = false;
      content.hidden = true;
    }
    errorBox.hidden = true;
    try {
      room = await Api.get("/teams/" + teamId);
      loading.hidden = true;
      content.hidden = false;
      renderHeader();
      renderMembers();
      renderOwnerPanel();
      await Promise.all([loadMessages(), loadRequests(), loadSharedTasks()]);
      if (hub && hub.state === signalR.HubConnectionState.Connected) {
        hub.invoke("JoinTeam", teamId).catch(() => {});
      }
    } catch (error) {
      loading.hidden = true;
      content.hidden = true;
      errorBox.hidden = false;
      UI.clear(errorBox);
      errorBox.appendChild(UI.errorBlock(error.message, () => loadRoom(true)));
    }
  }

  async function sendMessage(event) {
    event.preventDefault();
    const content = chatInput.value.trim();
    if (!content) return;
    UI.setLoading(chatSend, true, "…");
    try {
      const message = await Api.post("/teams/" + teamId + "/messages", { content });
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
    hub = window.App ? App.teamConnection : null;
    if (!hub) {
      const live = document.getElementById("chat-live");
      if (live) live.hidden = true;
      return;
    }
    hub.on("MessageReceived", (message) => {
      if (message && Number(message.teamId) === teamId) addMessage(message);
    });
    hub.on("MemberJoined", () => loadRoom(false));
    hub.on("MemberLeft", () => loadRoom(false));
    hub.on("LeaderboardUpdated", () => loadRoom(false));
    hub.on("JoinRequestReceived", () => loadRequests());
    hub.on("SessionStarted", (payload) => {
      if (payload && Number(payload.teamId) === teamId) loadRoom(false);
    });
    hub.on("SessionClosed", (payload) => {
      if (payload && Number(payload.teamId) === teamId) loadRoom(false);
    });
    if (hub.state === signalR.HubConnectionState.Connected) {
      hub.invoke("JoinTeam", teamId).catch(() => {});
    } else {
      hub.onreconnected(() => hub.invoke("JoinTeam", teamId).catch(() => {}));
    }
  }

  document.querySelectorAll("[data-room-tab]").forEach((tab) => {
    tab.addEventListener("click", () => {
      document.querySelectorAll("[data-room-tab]").forEach((other) => other.classList.toggle("active", other === tab));
      document.querySelectorAll("[data-mobile]").forEach((card) => {
        card.classList.toggle("active", card.dataset.mobile === tab.dataset.roomTab);
      });
    });
  });

  chatForm.addEventListener("submit", sendMessage);

  sharedForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    if (!sharedTitle.value.trim()) {
      UI.showFieldError(sharedTitle, "Enter a task title.");
      return;
    }
    const button = sharedForm.querySelector("button[type=submit]");
    UI.setLoading(button, true, "Adding…");
    try {
      await Api.post("/teams/" + teamId + "/tasks", {
        title: sharedTitle.value.trim(),
        priority: sharedPriority.value
      });
      sharedTitle.value = "";
      await loadRoom(false);
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      UI.setLoading(button, false);
    }
  });

  startSession.addEventListener("click", async () => {
    startSession.disabled = true;
    try {
      const session = await Api.post("/sessions", { timerMode: room.studyMode, teamId });
      location.href = "session-room.html?sessionId=" + session.sessionId;
    } catch (error) {
      UI.toast(error.message, "error");
      startSession.disabled = false;
      if (error.code === "team_session_active") loadRoom(false);
    }
  });

  leaveButton.addEventListener("click", async () => {
    const isOwner = room && room.role === "Owner";
    const ok = await UI.confirmDialog({
      title: "Leave this team?",
      message: isOwner
        ? "You are the owner. Ownership will pass to the earliest remaining member, or the team will be deleted if nobody else is left."
        : "You will stop seeing this team's chat, sessions and shared tasks.",
      confirmLabel: "Leave team"
    });
    if (!ok) return;
    try {
      await Api.post("/teams/" + teamId + "/leave");
      location.href = "teams.html";
    } catch (error) {
      UI.toast(error.message, "error");
    }
  });

  if (!teamId || Number.isNaN(teamId)) {
    loading.hidden = true;
    errorBox.hidden = false;
    errorBox.appendChild(UI.errorBlock("This team link is incomplete.", () => location.href = "teams.html"));
  } else {
    connectHub();
    loadRoom(true);
    window.setInterval(() => {
      if (!document.hidden && room) loadSharedTasks(true);
    }, 15000);
  }
})();
