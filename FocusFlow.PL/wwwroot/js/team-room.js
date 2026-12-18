/* Team room: members, leaderboard, shared tasks, owner controls. Chat lives on the community page. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }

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
  const sharedTasksEl = document.getElementById("shared-tasks");
  const sharedCount = document.getElementById("shared-count");
  const sharedForm = document.getElementById("shared-task-form");
  const sharedTitle = document.getElementById("shared-title");
  const sharedPriority = document.getElementById("shared-priority");
  const assignForm = document.getElementById("assign-task-form");
  const assignTitle = document.getElementById("assign-title");
  const assignMember = document.getElementById("assign-member");
  const assignPriority = document.getElementById("assign-priority");
  const assignHint = document.getElementById("assign-hint");

  let room = null;
  let requests = [];
  let sharedTasks = [];
  let hub = null;
  const openCommunity = document.getElementById("open-community");
  if (openCommunity) openCommunity.href = "/teams?teamId=" + teamId;

  /** Pomodoro / Normal as a localized label. */
  function modeLabel(mode) {
    return String(mode) === "Normal" ? T("TR.ModeNormal") : T("TR.ModePomodoro");
  }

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
    metaEl.appendChild(UI.el("span", { class: "chip", text: T("TR.ModeChip", modeLabel(room.studyMode)) }));
    metaEl.appendChild(UI.el("span", { class: "chip", text: T("TR.AccessChip", room.accessMode) }));
    metaEl.appendChild(UI.el("span", { class: "badge " + (room.role === "Owner" ? "badge-primary" : ""), text: room.role === "Owner" ? T("TR.Owner") : T("TR.Member") }));
    metaEl.appendChild(UI.el("span", { class: "small muted", text: room.memberCount === 1 ? T("Teams.MemberOne") : T("Teams.MemberWord", room.memberCount) }));
    document.title = room.teamName + " — Focus Flow";

    if (room.activeSession) {
      enterSession.hidden = false;
      enterSession.href = "/session-room?sessionId=" + room.activeSession.sessionId;
      startSession.hidden = true;
      activeBanner.hidden = false;
      UI.clear(activeBanner);
      activeBanner.append(
        UI.el("span", { text: T("TR.SessionStartedBanner", room.activeSession.startedByName, modeLabel(room.activeSession.timerMode)) }),
        (() => {
          const link = UI.el("a", { class: "btn btn-sm btn-primary", href: "/session-room?sessionId=" + room.activeSession.sessionId, text: T("TR.EnterSession") });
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
        isYou(member.userId) ? UI.el("span", { class: "you-tag", text: T("Dm.You") }) : null,
        member.role === "Owner" ? UI.el("span", { class: "badge badge-primary", text: T("TR.Owner") }) : null
      ]);
      membersEl.appendChild(UI.el("div", { class: "member-row" }, [
        UI.avatarElement({ userId: member.userId, name: member.name, avatarUrl: member.avatarUrl }, "avatar-sm"),
        UI.rankBadge(member.rank),
        UI.el("div", { class: "member-main" }, [
          name,
          UI.el("div", { class: "member-sub", text: member.totalCompleted === 1 ? T("TR.TasksDoneOne") : T("TR.TasksDoneMany", member.totalCompleted) })
        ]),
        UI.el("div", { class: "member-total", text: String(member.totalCompleted) })
      ]));
    });

    if (room.lastSessionWinner) {
      lastWinner.hidden = false;
      UI.clear(lastWinner);
      lastWinner.append(
        UI.el("span", { "aria-hidden": "true", text: "★" }),
        UI.el("span", { text: T("TR.LastWinnerFull", room.lastSessionWinner.name, room.lastSessionWinner.tasksCompleted) })
      );
    } else {
      lastWinner.hidden = true;
    }
  }

  function renderOwnerPanel() {
    UI.clear(ownerPanel);
    if (!room.isOwner) return;
    const panel = UI.el("div", { class: "owner-panel" });
    panel.appendChild(UI.el("h3", { text: T("TR.OwnerControls") }));

    const linkRow = UI.el("div", { class: "invite-link-row" });
    const linkInput = UI.el("input", { class: "input", type: "text", readonly: true, value: room.inviteLink || "", "aria-label": T("TR.InviteLink") });
    const copy = UI.el("button", { class: "btn btn-sm", type: "button", text: T("TR.CopyLink") });
    copy.addEventListener("click", async () => {
      try {
        await navigator.clipboard.writeText(room.inviteLink || "");
        UI.toast(T("TR.InviteCopied"), "success");
      } catch {
        linkInput.select();
        document.execCommand("copy");
        UI.toast(T("TR.InviteCopied"), "success");
      }
    });
    linkRow.append(linkInput, copy);
    panel.appendChild(linkRow);

    panel.appendChild(UI.el("div", { class: "section-label", text: T("TR.Access") }));
    const toggle = UI.el("div", { class: "access-toggle" });
    ["Open", "Closed"].forEach((mode) => {
      const option = UI.el("button", {
        class: "access-option" + (room.accessMode === mode ? " active" : ""),
        type: "button",
        text: T(mode === "Open" ? "TR.Open" : "TR.Closed")
      });
      option.addEventListener("click", async () => {
        if (room.accessMode === mode) return;
        try {
          await Api.put("/teams/" + teamId + "/access", { accessMode: mode });
          room.accessMode = mode;
          renderHeader();
          renderOwnerPanel();
          UI.toast(T("TR.AccessSetTo", T(mode === "Open" ? "TR.Open" : "TR.Closed")), "success");
        } catch (error) {
          UI.toast(error.message, "error");
        }
      });
      toggle.appendChild(option);
    });
    panel.appendChild(toggle);
    panel.appendChild(UI.el("p", { class: "small muted", text: room.accessMode === "Open" ? T("TR.OpenHint") : T("TR.ClosedHint") }));

    panel.appendChild(UI.el("div", { class: "section-label", text: requests.length ? T("TR.PendingCount", requests.length) : T("TR.Pending") }));
    if (!requests.length) {
      panel.appendChild(UI.el("p", { class: "small muted", text: T("TR.NoPending") }));
    } else {
      requests.forEach((request) => {
        const accept = UI.el("button", { class: "btn btn-sm btn-primary", type: "button", text: T("TR.Accept") });
        accept.addEventListener("click", () => decideRequest(request, true, accept));
        const reject = UI.el("button", { class: "btn btn-sm btn-ghost", type: "button", text: T("TR.Reject") });
        reject.addEventListener("click", () => decideRequest(request, false, reject));
        panel.appendChild(UI.el("div", { class: "request-row" }, [
          UI.el("div", { class: "request-main" }, [
            UI.el("div", { class: "request-name", text: request.name }),
            UI.el("div", { class: "small muted", text: request.source === "Link" ? T("TR.ViaInvite") : T("TR.ViaSearch") })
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
        UI.toast(T("TR.Joined", request.name), "success");
      } else {
        await Api.post("/teams/" + teamId + "/requests/" + request.invitationId + "/reject");
        UI.toast(T("TR.Rejected"), "success");
      }
      await Promise.all([loadRoom(false), loadRequests()]);
    } catch (error) {
      UI.toast(error.message, "error");
      UI.setLoading(button, false);
    }
  }

  function priorityOptions(selected) {
    return ["High", "Medium", "Low"].map((value) =>
      UI.el("option", { value, text: T("Common.Priority." + value), selected: value === selected })
    );
  }

  async function respondToTask(task, action, button) {
    UI.setLoading(button, true, "…");
    try {
      await Api.post("/teams/" + teamId + "/tasks/" + task.teamTaskId + "/respond", { action });
      UI.toast(T("TR.ResponseSaved"), "success");
      await loadSharedTasks(false);
    } catch (error) {
      UI.toast(error.message, "error");
      UI.setLoading(button, false);
    }
  }

  /** Who the task belongs to, and the member's answer on it. */
  function assignmentMeta(task) {
    if (!task.assignmentStatus) return null;
    const mine = isYou(task.assignedToUserId);
    const who = mine ? T("TR.ForYou") : (task.assignedToName || T("Teams.Member"));
    const label = task.assignmentStatus === "Pending"
      ? T("TR.AssignmentPending", who)
      : (task.assignmentStatus === "Accepted" ? T("TR.AssignmentAccepted", who) : T("TR.AssignmentRejected", who));
    const meta = UI.el("div", { class: "mini-task-meta" });
    meta.appendChild(UI.el("span", { class: "assign-chip " + String(task.assignmentStatus).toLowerCase(), text: label }));
    if (task.ownerPriority && task.ownerPriority !== task.priority) {
      meta.appendChild(UI.el("span", { class: "assign-chip owner", text: T("TR.OwnerPriority", T("Common.Priority." + task.ownerPriority)) }));
    }

    if (mine && task.assignmentStatus === "Pending") {
      const accept = UI.el("button", { class: "btn btn-primary btn-sm", type: "button", text: T("TR.Accept") });
      accept.addEventListener("click", (event) => {
        event.preventDefault();
        respondToTask(task, "accept", accept);
      });
      const reject = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: T("TR.Reject") });
      reject.addEventListener("click", (event) => {
        event.preventDefault();
        respondToTask(task, "reject", reject);
      });
      meta.appendChild(UI.el("span", { class: "assign-actions" }, [accept, reject]));
    }

    if (mine && task.assignmentStatus === "Accepted") {
      const select = UI.el("select", { class: "select assign-priority", "aria-label": T("TR.MyPriority"), title: T("TR.MyPriority") },
        priorityOptions(task.memberPriority || task.priority));
      select.addEventListener("click", (event) => event.preventDefault());
      select.addEventListener("change", async () => {
        select.disabled = true;
        try {
          await Api.patch("/teams/" + teamId + "/tasks/" + task.teamTaskId + "/my-priority", { priority: select.value });
          UI.toast(T("TR.PrioritySaved"), "success");
          await loadSharedTasks(false);
        } catch (error) {
          UI.toast(error.message, "error");
          select.disabled = false;
        }
      });
      meta.appendChild(select);
    }

    return meta;
  }

  function renderSharedTasks() {
    UI.clear(sharedTasksEl);
    const tasks = sharedTasks || [];
    sharedCount.textContent = String(tasks.length);
    if (!tasks.length) {
      sharedTasksEl.appendChild(UI.emptyState("▤", T("TR.NoShared"), T("TR.NoSharedHint")));
      return;
    }
    const groups = UI.groupTasks(tasks);
    ["High", "Medium", "Low"].forEach((priority) => {
      const items = groups[priority];
      if (!items.length) return;
      sharedTasksEl.appendChild(UI.el("div", { class: "mini-priority " + priority.toLowerCase(), text: T("Common.Priority." + priority) + " (" + items.length + ")" }));
      items.forEach((task) => {
        const meta = assignmentMeta(task);
        const checkbox = UI.el("input", { type: "checkbox", checked: task.isDone, "aria-label": T("Dash.MarkDone", task.title) });
        if (task.assignmentStatus === "Pending" && isYou(task.assignedToUserId)) {
          checkbox.disabled = true;
        }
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
        const edit = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: T("Common.Edit"), "aria-label": T("Tasks.EditAria", task.title) });
        edit.addEventListener("click", () => editSharedTask(task));
        const remove = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: "×", "aria-label": T("Tasks.DeleteAria", task.title) });
        remove.addEventListener("click", () => deleteSharedTask(task));
        const actions = [edit];
        if (room && room.isOwner) {
          const assign = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: T("TR.AssignAction"), "aria-label": T("TR.AssignTask") });
          assign.addEventListener("click", () => assignExistingTask(task));
          actions.push(assign);
        }
        actions.push(remove);

        const row = UI.el(meta ? "div" : "label", { class: "mini-task" + (task.isDone ? " done" : "") + (meta ? " assigned" : "") });
        const head = meta ? UI.el("label", { class: "mini-task-main" }) : row;
        head.appendChild(checkbox);
        head.appendChild(UI.el("span", { text: task.title }));
        head.appendChild(UI.el("span", { class: "task-actions", style: "margin-left:auto" }, actions));
        if (meta) {
          row.appendChild(head);
          row.appendChild(meta);
        }
        sharedTasksEl.appendChild(row);
      });
    });
  }

  /** Owner hands an existing shared task to a member. */
  function assignExistingTask(task) {
    const member = UI.el("select", { class: "select" }, (room.members || []).map((m) =>
      UI.el("option", { value: m.userId, text: m.name, selected: m.userId === task.assignedToUserId })
    ));
    const priority = UI.el("select", { class: "select" }, priorityOptions(task.ownerPriority || task.priority));
    UI.modal({
      title: T("TR.AssignTask"),
      body: UI.el("form", null, [UI.field(T("TR.AssignTo"), member), UI.field(T("TeamRoom.Priority"), priority)]),
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("TR.AssignAction"),
          className: "btn-primary",
          onClick: async ({ button }) => {
            if (!member.value) {
              UI.showFieldError(member, T("TR.ChooseMember"));
              return false;
            }
            UI.setLoading(button, true, T("Common.Saving"));
            try {
              await Api.post("/teams/" + teamId + "/tasks/assign", {
                teamTaskId: task.teamTaskId,
                assigneeUserId: member.value,
                priority: priority.value
              });
              await loadSharedTasks(false);
              UI.toast(T("TR.AssignedOk", member.options[member.selectedIndex].text), "success");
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

  /** Owner-only composer that creates a task already assigned to a member. */
  function renderAssignForm() {
    if (!assignForm) return;
    const owner = !!(room && room.isOwner);
    assignForm.hidden = !owner;
    if (assignHint) assignHint.hidden = !owner;
    if (!owner) return;
    const previous = assignMember.value;
    UI.clear(assignMember);
    (room.members || []).forEach((member) => {
      assignMember.appendChild(UI.el("option", {
        value: member.userId,
        text: isYou(member.userId) ? member.name + " (" + T("Dm.You") + ")" : member.name,
        selected: member.userId === previous
      }));
    });
  }

  function editSharedTask(task) {
    const title = UI.el("input", { class: "input", type: "text", value: task.title, maxlength: "200" });
    const priority = UI.el("select", { class: "select" }, priorityOptions(task.priority));
    UI.modal({
      title: T("TR.EditShared"),
      body: UI.el("form", null, [UI.field(T("Tasks.TitleLabel"), title), UI.field(T("Tasks.Priority"), priority)]),
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Common.Save"),
          className: "btn-primary",
          onClick: async ({ button }) => {
            if (!title.value.trim()) {
              UI.showFieldError(title, T("Tasks.EnterTitle"));
              return false;
            }
            UI.setLoading(button, true, T("Common.Saving"));
            try {
              await Api.patch("/teams/" + teamId + "/tasks/" + task.teamTaskId, {
                title: title.value.trim(),
                priority: priority.value
              });
              await loadRoom(false);
              UI.toast(T("TR.SharedUpdated"), "success");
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
      title: T("TR.DeleteSharedTitle"),
      message: T("TR.DeleteSharedConfirm", task.title),
      confirmLabel: T("Common.Delete")
    });
    if (!ok) return;
    try {
      await Api.del("/teams/" + teamId + "/tasks/" + task.teamTaskId);
      await loadRoom(false);
      UI.toast(T("TR.SharedDeleted"), "success");
    } catch (error) {
      UI.toast(error.message, "error");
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
          UI.el("span", { text: requests.length === 1 ? T("TR.WaitingJoinOne") : T("TR.WaitingJoinMany", requests.length) }),
          (() => {
            const button = UI.el("button", { class: "btn btn-sm", type: "button", text: T("TR.ReviewRequests") });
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
      renderAssignForm();
      await Promise.all([loadRequests(), loadSharedTasks()]);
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

  function connectHub() {
    hub = window.App ? App.teamConnection : null;
    if (!hub) {
      return;
    }
    hub.on("MemberJoined", () => loadRoom(false));
    hub.on("MemberLeft", () => loadRoom(false));
    hub.on("LeaderboardUpdated", () => loadRoom(false));
    hub.on("JoinRequestReceived", () => loadRequests());
    hub.on("SharedBoxChanged", (tasks) => {
      if (!Array.isArray(tasks)) return;
      sharedTasks = tasks;
      renderSharedTasks();
    });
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

  sharedForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    if (!sharedTitle.value.trim()) {
      UI.showFieldError(sharedTitle, T("Tasks.EnterTitle"));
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

  if (assignForm) {
    assignForm.addEventListener("submit", async (event) => {
      event.preventDefault();
      const title = assignTitle.value.trim();
      if (!title) {
        UI.showFieldError(assignTitle, T("Tasks.EnterTitle"));
        return;
      }
      if (!assignMember.value) {
        UI.showFieldError(assignMember, T("TR.ChooseMember"));
        return;
      }
      const button = assignForm.querySelector("button[type=submit]");
      UI.setLoading(button, true, T("Common.Saving"));
      try {
        await Api.post("/teams/" + teamId + "/tasks/assign", {
          assigneeUserId: assignMember.value,
          title,
          priority: assignPriority.value
        });
        assignTitle.value = "";
        UI.clearFieldErrors(assignForm);
        await loadSharedTasks(false);
        UI.toast(T("TR.AssignedOk", assignMember.options[assignMember.selectedIndex].text), "success");
      } catch (error) {
        UI.toast(error.message, "error");
      } finally {
        UI.setLoading(button, false);
      }
    });
  }

  startSession.addEventListener("click", async () => {
    startSession.disabled = true;
    try {
      const session = await Api.post("/sessions", { timerMode: room.studyMode, teamId });
      location.href = "/session-room?sessionId=" + session.sessionId;
    } catch (error) {
      UI.toast(error.message, "error");
      startSession.disabled = false;
      if (error.code === "team_session_active") loadRoom(false);
    }
  });

  leaveButton.addEventListener("click", async () => {
    const isOwner = room && room.role === "Owner";
    const ok = await UI.confirmDialog({
      title: T("TR.LeaveTitle"),
      message: isOwner
        ? T("TR.OwnerLeave")
        : T("TR.MemberLeave"),
      confirmLabel: T("TR.LeaveAction")
    });
    if (!ok) return;
    try {
      await Api.post("/teams/" + teamId + "/leave");
      location.href = "/teams";
    } catch (error) {
      UI.toast(error.message, "error");
    }
  });

  if (!teamId || Number.isNaN(teamId)) {
    loading.hidden = true;
    errorBox.hidden = false;
    errorBox.appendChild(UI.errorBlock(T("TR.LinkIncomplete"), () => location.href = "/teams"));
  } else {
    connectHub();
    loadRoom(true);
    window.setInterval(() => {
      if (!document.hidden && room) loadSharedTasks(true);
    }, 15000);
  }
})();
