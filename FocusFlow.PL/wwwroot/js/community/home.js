/* Team home: the overview pane (live session, leaderboard, shared tasks, invite). */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }
  const C = window.Community;

  function card(title, badge, children) {
    return UI.el("section", { class: "ws-card" }, [
      UI.el("div", { class: "ws-card-head" }, [UI.el("h3", { text: title }), badge === null || badge === undefined ? null : UI.el("span", { class: "badge", text: String(badge) })]),
      children
    ]);
  }

  function leaderboard(room) {
    const members = (room.members || []).slice().sort((a, b) => (a.rank || 99) - (b.rank || 99)).slice(0, 6);
    const list = UI.el("div", { class: "ws-list" });
    if (!members.length) list.appendChild(UI.el("p", { class: "small muted", text: T("TeamHome.NoMembers") }));
    members.forEach((member) => {
      const you = C.isMe(member.userId);
      const row = UI.el("div", { class: "ws-list-row" }, [
        UI.el("span", { class: "ws-rank rank-" + Math.min(member.rank || 9, 4), text: String(member.rank || "–") }),
        UI.avatarElement({ userId: member.userId, name: member.name, avatarUrl: member.avatarUrl }, "avatar-sm"),
        UI.el("div", { class: "ws-list-copy" }, [
          UI.el("strong", { text: member.name + (you ? " (you)" : "") }),
          UI.el("small", { text: (member.role || T("TeamHome.Member")) + " · " + (member.totalCompleted || 0) + " tasks done" })
        ])
      ]);
      if (!you) {
        const dm = UI.el("button", { type: "button", class: "ws-icon-action", title: "Message " + member.name, "aria-label": "Message " + member.name, text: "💬" });
        dm.addEventListener("click", () => C.openDm(member.userId, member.name));
        row.appendChild(dm);
      }
      list.appendChild(row);
    });
    return list;
  }

  function tasksCard(teamId, tasks, onChange) {
    const body = UI.el("div", { class: "ws-list" });
    const open = tasks.filter((t) => !t.isDone);
    const done = tasks.length - open.length;
    open.slice(0, 6).forEach((task) => {
      const box = UI.el("input", { type: "checkbox", class: "task-check", "aria-label": "Mark " + task.title + " done" });
      box.addEventListener("change", async () => {
        box.disabled = true;
        try { await Api.patch("/teams/" + teamId + "/tasks/" + task.teamTaskId, { isDone: true }); onChange(); }
        catch (error) { box.checked = false; box.disabled = false; C.fail(error); }
      });
      body.appendChild(UI.el("div", { class: "ws-list-row" }, [box, UI.el("div", { class: "ws-list-copy" }, [UI.el("strong", { text: task.title })]), UI.priorityChip(task.priority)]));
    });
    if (!open.length) body.appendChild(UI.el("p", { class: "small muted", text: tasks.length ? T("TeamHome.AllDone") : T("TeamHome.NoSharedTasks") }));
    const input = UI.el("input", { class: "input", type: "text", maxlength: "200", placeholder: T("TeamHome.AddSharedTask"), "aria-label": T("TeamHome.SharedTaskTitle") });
    const add = UI.el("button", { class: "btn btn-primary btn-sm", type: "submit", text: T("Common.Add") });
    const form = UI.el("form", { class: "ws-inline-form" }, [input, add]);
    form.addEventListener("submit", async (event) => {
      event.preventDefault();
      if (!input.value.trim()) return;
      UI.setLoading(add, true, "…");
      try { await Api.post("/teams/" + teamId + "/tasks", { title: input.value.trim(), priority: "Medium" }); onChange(); }
      catch (error) { C.fail(error); UI.setLoading(add, false); }
    });
    const more = UI.el("a", { class: "small", href: "/team-room?teamId=" + teamId, text: T("TeamHome.OpenBoard") });
    return card(T("TeamHome.SharedTasks"), open.length + (done ? " open · " + done + " done" : " open"), UI.el("div", null, [body, form, more]));
  }

  C.openHome = async function () {
    const root = UI.el("div", { class: "ws-home" }, UI.loadingBlock(T("TeamHome.Loading")));
    const view = { root, destroy() { view.dead = true; root.remove(); }, focus() {} };
    C.mountView(view, { type: "home", title: T("TeamHome.Title"), topic: T("TeamHome.Subtitle"), threads: false, hash: "home" });
    try {
      const teamId = C.state.teamId;
      const [room, tasks] = await Promise.all([
        Api.get("/teams/" + teamId),
        Api.get("/teams/" + teamId + "/tasks").catch(() => [])
      ]);
      if (view.dead) return;
      C.state.room = room;
      UI.clear(root);

      const live = room.activeSession;
      const start = live
        ? UI.el("a", { class: "btn btn-primary", href: "/session-room?sessionId=" + live.sessionId, text: T("Community.JoinLive") })
        : UI.el("button", { class: "btn btn-primary", type: "button", text: T("Nav.StartFocusSession") });
      if (!live) {
        start.addEventListener("click", async () => {
          start.disabled = true;
          try {
            const session = await Api.post("/sessions", { timerMode: room.studyMode, teamId });
            location.href = "/session-room?sessionId=" + session.sessionId;
          } catch (error) {
            start.disabled = false;
            C.fail(error);
          }
        });
      }
      const settings = UI.el("a", { class: "btn", href: "/team-room?teamId=" + teamId, text: room.isOwner ? T("TeamHome.Settings") : T("Nav.TeamRoom") });
      root.appendChild(UI.el("div", { class: "ws-home-hero" }, [
        UI.el("div", { class: "ws-home-copy" }, [
          UI.el("h1", { text: room.teamName }),
          UI.el("p", { text: room.memberCount + (room.memberCount === 1 ? " member" : " members") + " · " + room.studyMode + " mode · " + room.accessMode + " access · you are " + (room.role || "a member") })
        ]),
        UI.el("div", { class: "ws-home-actions" }, [start, settings])
      ]));

      if (live) {
        root.appendChild(UI.el("div", { class: "ws-live" }, [
          UI.el("span", { class: "ff-live-pip" }),
          UI.el("div", null, [UI.el("strong", { text: T("TeamHome.SessionLive") }), UI.el("small", { text: (live.startedByName || T("TeamHome.Someone")) + " started a " + String(live.timerMode || "").toLowerCase() + " session." })])
        ]));
      }

      const invite = [];
      if (room.inviteLink) {
        invite.push(UI.el("p", { class: "small muted", text: T("TeamHome.InviteHint") }));
        invite.push(UI.el("code", { class: "ff-myid-code", text: room.inviteLink }));
        const copy = UI.el("button", { class: "btn btn-sm", type: "button", text: T("TeamHome.CopyInvite") });
        copy.addEventListener("click", () => window.App.copyText(room.inviteLink, T("TeamHome.InviteCopied")));
        invite.push(copy);
      }
      const people = UI.el("button", { class: "btn btn-sm btn-primary", type: "button", text: T("TeamHome.AddFriend") });
      people.addEventListener("click", () => window.App.openAddPeople());
      invite.push(people);
      if (room.pendingRequestsCount) {
        invite.push(UI.el("a", { class: "small", href: "/team-room?teamId=" + teamId, text: T("TeamHome.JoinRequests", room.pendingRequestsCount) }));
      }

      const refresh = () => C.openHome();
      root.appendChild(UI.el("div", { class: "ws-home-grid" }, [
        card(T("TeamHome.Leaderboard"), (room.members || []).length, leaderboard(room)),
        tasksCard(teamId, Array.isArray(tasks) ? tasks : [], refresh),
        card(T("TeamHome.InviteAndPeople"), null, UI.el("div", { class: "ws-stack" }, invite)),
        room.lastSessionWinner ? card(T("TeamHome.LastSession"), null, UI.el("div", { class: "ws-winner" }, [
          UI.el("span", { class: "ws-winner-trophy", text: "🏆" }),
          UI.el("strong", { text: room.lastSessionWinner.name }),
          UI.el("small", { text: room.lastSessionWinner.tasksCompleted + " tasks completed" })
        ])) : null
      ]));
    } catch (error) {
      if (view.dead) return;
      UI.clear(root);
      root.appendChild(UI.errorBlock(error.message, () => C.openHome()));
    }
  };
})();
