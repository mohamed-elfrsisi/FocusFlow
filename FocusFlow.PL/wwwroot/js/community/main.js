/* Bootstrap for the Teams workspace (Slack structure: team sidebar, message pane, details pane). */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }
  const C = window.Community;
  const $ = (id) => document.getElementById(id);
  const LAST_TEAM_KEY = "ff_last_team";
  const isPhone = () => Boolean(window.MobileNav && MobileNav.isMobile());

  let currentView = null;
  let threadPane = null;
  let friendsPanel = null;

  /* ------------------------------------------------------------ right pane */
  function showRight(tab) {
    ["members", "thread", "friends"].forEach((name) => {
      $("cm-right-" + name).hidden = name !== tab;
      document.querySelector('[data-right-tab="' + name + '"]').classList.toggle("active", name === tab);
    });
    $("cm-right").classList.add("open");
    $("cm-shell").classList.add("right-open");
  }

  function closeThread() {
    if (threadPane) { threadPane.destroy(); threadPane = null; }
    UI.clear($("cm-thread-body"));
    document.querySelector('[data-right-tab="thread"]').hidden = true;
    showRight("members");
  }

  function openMembersSheet() {
    if (!isPhone()) { showRight("members"); return; }
    const node = $("cm-members");
    if (!node || node.dataset.sheetOpen === "1") return;
    const original = node.parentElement;
    node.dataset.sheetOpen = "1";
    MobileNav.openSheet({
      title: T("Community.Members"),
      full: true,
      content: node,
      onClose: () => {
        delete node.dataset.sheetOpen;
        if (original) original.appendChild(node);
      }
    });
  }

  async function openThread(message) {
    try {
      const thread = message.startedThreadId
        ? { threadId: message.startedThreadId, title: message.content.slice(0, 100), isArchived: false, channelId: message.channelId }
        : await Api.post(C.channelPath(message.channelId, "/messages/" + message.messageId + "/thread"), { title: null });
      if (threadPane) threadPane.destroy();
      $("cm-thread-title").textContent = thread.title;
      UI.clear($("cm-thread-body"));
      $("cm-thread-body").appendChild(UI.el("div", { class: "cm-thread-root" }, [
        UI.el("div", { class: "cm-author", text: message.senderName }), UI.el("div", { class: "cm-body" }, C.richText(message.content))]));
      threadPane = C.createPane({ channelId: message.channelId, threadId: thread.threadId, placeholder: T("Chat.ReplyInThread") });
      $("cm-thread-body").appendChild(threadPane.root);
      document.querySelector('[data-right-tab="thread"]').hidden = false;
      $("cm-thread-archive").onclick = async () => {
        try { await Api.post(C.channelPath(message.channelId, "/threads/" + thread.threadId + "/archive")); UI.toast(T("Chat.ThreadArchived"), "success"); closeThread(); }
        catch (error) { C.fail(error); }
      };
      showRight("thread");
      threadPane.focus();
    } catch (error) { C.fail(error); }
  }

  async function listThreads() {
    const channelId = C.state.channelId || ((C.allChannels().find((c) => c.type === T("Community.Text")) || {}).channelId);
    if (!channelId) { UI.toast(T("Community.CreateChannelFirst"), "info"); return; }
    const body = UI.el("div", null, UI.loadingBlock(T("Community.LoadingThreads")));
    const dialog = UI.modal({ title: T("Community.Threads"), body, actions: [{ label: T("Common.Close"), className: "btn-ghost" }] });
    try {
      const threads = await Api.get(C.channelPath(channelId, "/threads"));
      UI.clear(body);
      if (!threads.length) body.appendChild(UI.el("p", { class: "small muted", text: T("Chat.NoThreads") }));
      threads.forEach((thread) => {
        const row = UI.el("button", { type: "button", class: "cm-thread-row" }, [
          UI.el("strong", { text: thread.title }),
          UI.el("span", { class: "small muted", text: thread.replyCount + " replies · " + thread.createdByName + (thread.isArchived ? " · archived" : "") })]);
        row.addEventListener("click", async () => {
          dialog.close();
          if (C.state.channelId !== channelId || (C.state.view && C.state.view.type !== "channel")) C.selectChannel(channelId);
          const page = await Api.get(C.channelPath(channelId, "/messages?limit=100")).catch(() => []);
          const root = page.find((m) => m.messageId === thread.rootMessageId);
          openThread(root || { channelId, messageId: thread.rootMessageId, startedThreadId: thread.threadId, content: thread.title, senderName: thread.createdByName });
        });
        body.appendChild(row);
      });
    } catch (error) { UI.clear(body); body.appendChild(UI.errorBlock(error.message)); }
  }

  /* ------------------------------------------------------------ AI helpers */
  const ymd = (date) => date.getFullYear() + "-" + String(date.getMonth() + 1).padStart(2, "0") + "-" + String(date.getDate()).padStart(2, "0");
  const fulfilled = (result, fallback) => (result.status === "fulfilled" && result.value != null ? result.value : fallback);

  async function loadSelfFacts() {
    const today = ymd(new Date());
    const [dashR, openR, doneR, teamsR, friendsR] = await Promise.allSettled([
      Api.get("/dashboard"), Api.get("/tasks?status=open"), Api.get("/tasks?status=done"), Api.get("/teams"), Api.get("/friends")
    ]);
    const dashboard = fulfilled(dashR, null);
    const open = fulfilled(openR, []);
    const done = fulfilled(doneR, []);
    const teams = fulfilled(teamsR, []);
    const friends = fulfilled(friendsR, { friends: [] });
    const completedDays = new Set(done.filter((task) => task.completedAt).map((task) => String(task.completedAt).slice(0, 10)));
    let streak = 0;
    const cursor = new Date();
    if (!completedDays.has(today)) cursor.setDate(cursor.getDate() - 1);
    while (completedDays.has(ymd(cursor))) { streak += 1; cursor.setDate(cursor.getDate() - 1); }
    const weekStart = new Date();
    weekStart.setDate(weekStart.getDate() - 6);
    const last7 = done.filter((task) => task.completedAt).filter((task) => {
      const value = String(task.completedAt).slice(0, 10);
      return value >= ymd(weekStart) && value <= today;
    }).length;

    return {
      dailyTarget: dashboard ? dashboard.goals.daily.target : 0,
      dailyDone: dashboard ? dashboard.goals.daily.done : 0,
      weeklyTarget: dashboard ? dashboard.goals.weekly.target : 0,
      weeklyDone: dashboard ? dashboard.goals.weekly.done : 0,
      openTasks: open.length,
      overdue: open.filter((task) => task.dueDate < today).length,
      doneToday: done.filter((task) => task.completedAt && String(task.completedAt).slice(0, 10) === today).length,
      streak,
      last7,
      prev7: 0,
      onTimeRate: null,
      libraryCount: dashboard ? dashboard.libraryCount : 0,
      highOpen: open.filter((task) => String(task.priority).toLowerCase() === "high").length,
      mediumOpen: open.filter((task) => String(task.priority).toLowerCase() === "medium").length,
      lowOpen: open.filter((task) => String(task.priority).toLowerCase() === "low").length,
      teamCount: teams.length,
      friendCount: (friends.friends || []).length
    };
  }

  function activeTextChannelId() {
    if (C.state.channelId) return C.state.channelId;
    const channel = C.allChannels().find((item) => item.type === T("Community.Text"));
    return channel ? channel.channelId : null;
  }

  function reportList(label, values) {
    if (!values || !values.length) return null;
    return UI.el("div", { class: "ai-report-block" }, [
      UI.el("span", { class: "ai-report-label", text: label }),
      UI.el("ul", null, values.map((value) => UI.el("li", { text: value })))
    ]);
  }

  async function openAiRecap() {
    const channelId = activeTextChannelId();
    if (!channelId) { UI.toast(T("Community.OpenTextFirst"), "info"); return; }
    const channel = C.channel(channelId);
    const body = UI.el("div", null, UI.loadingBlock(T("Community.Reading")));
    UI.modal({ title: T("Community.AiRecap") + (channel ? " — #" + channel.name : ""), body, size: "lg", actions: [{ label: T("Common.Close"), className: "btn-ghost" }] });
    try {
      const [messages, self] = await Promise.all([
        Api.get(C.channelPath(channelId, "/messages?limit=50")),
        loadSelfFacts()
      ]);
      const result = await Api.post("/ai/team/coach", {
        channelId,
        availableMinutes: 25,
        messages: messages.map((message) => ({ senderName: message.senderName, content: message.content, createdAt: message.createdAt })),
        self
      });
      UI.clear(body);
      body.appendChild(UI.el("div", { class: "ai-report" }, [
        UI.el("span", { class: "ai-report-label", text: T("Community.TalkingAbout") }),
        UI.el("p", { text: result.summary }),
        reportList("Do this next", result.actionItems),
        result.focusSuggestion ? UI.el("div", { class: "ai-report-block" }, [
          UI.el("span", { class: "ai-report-label", text: T("Community.FocusIdea") }),
          UI.el("p", { text: result.focusSuggestion })
        ]) : null
      ]));
    } catch (error) {
      UI.clear(body);
      body.appendChild(UI.errorBlock(error.message));
    }
  }

  async function openMySpamReport() {
    const channelId = activeTextChannelId();
    if (!channelId) { UI.toast(T("Community.OpenTextFirst"), "info"); return; }
    const body = UI.el("div", null, UI.loadingBlock(T("Community.CheckingMessages")));
    UI.modal({ title: T("Community.MyReport"), body, size: "lg", actions: [{ label: T("Common.Close"), className: "btn-ghost" }] });
    try {
      const messages = await Api.get(C.channelPath(channelId, "/messages?limit=100"));
      const mine = messages.filter((message) => C.isMe(message.senderId));
      if (!mine.length) {
        UI.clear(body);
        body.appendChild(UI.el("p", { class: "small muted", text: T("Community.NothingToReview") }));
        return;
      }
      const result = await Api.post("/ai/team/spam-report", {
        messages: mine.map((message) => ({ content: message.content, createdAt: message.createdAt }))
      });
      UI.clear(body);
      const badgeClass = result.risk === "high" ? "badge-danger" : result.risk === "medium" ? "badge-warning" : "badge-success";
      body.appendChild(UI.el("div", { class: "ai-report" }, [
        UI.el("div", { class: "ai-report-head" }, [
          UI.el("span", { class: "badge " + badgeClass, text: (result.risk || "low").toUpperCase() + " RISK" }),
          UI.el("strong", { text: result.isSpamming ? T("Community.SpamDetected") : T("Community.LooksNormal") })
        ]),
        UI.el("p", { text: result.summary }),
        reportList("Signals", result.signals),
        reportList(T("Community.HowToImprove"), result.advice)
      ]));
    } catch (error) {
      UI.clear(body);
      body.appendChild(UI.errorBlock(error.message));
    }
  }

  /* ------------------------------------------------------------ main views */
  /** Shows a view (channel, DM or team home) in the message pane and updates the header. */
  C.mountView = function (view, header) {
    if (currentView && currentView !== view) currentView.destroy();
    currentView = view;
    UI.clear($("cm-main-body"));
    $("cm-main-body").appendChild(view.root);
    $("cm-channel-title").textContent = header.title;
    $("cm-channel-topic").textContent = header.topic || "";
    $("cm-threads-btn").hidden = header.threads === false;
    C.state.view = { type: header.type };
    history.replaceState(Object.assign({}, history.state || {}), "", "#" + header.hash);
    try { localStorage.setItem("ff_ws_view_" + C.state.teamId, header.hash); } catch {}
    $("cm-shell").classList.remove("sidebar-open");
    renderQuick();
    C.renderSidebar();
    if (isPhone() && !C.state.mobileSuppressScreen) {
      if (document.body.dataset.screen === "chat") document.body.dataset.level = "detail";
      else MobileNav.Screens.push("chat", { viewType: header.type });
    }
    C.emit("ViewChanged", C.state.view);
  };

  C.selectChannel = function (channelId) {
    const channel = C.channel(channelId);
    if (!channel || channel.type !== T("Community.Text")) return;
    C.state.channelId = channel.channelId;
    C.state.unread[channel.channelId] = 0;
    const pane = C.createPane({ channelId: channel.channelId, onOpenThread: openThread, placeholder: T("Community.MessageHash") + channel.name });
    const view = { root: pane.root, destroy: () => pane.destroy(), focus: () => pane.focus() };
    C.mountView(view, { type: "channel", title: "# " + channel.name, topic: channel.topic || T("Community.AddTopic"), threads: true, hash: "channel=" + channel.channelId });
    if (threadPane) closeThread();
    view.focus();
  };

  C.openDirectMessage = (userId, name) => C.openDm(userId, name);

  /* --------------------------------------------------------- team sidebar */
  function quickItem(opts) {
    const tag = opts.href ? "a" : "button";
    const node = UI.el(tag, { class: "ff-side-item" + (opts.active ? " active" : ""), href: opts.href || null, type: opts.href ? null : "button" }, [
      UI.el("span", { class: "ff-side-ico", text: opts.glyph }),
      UI.el("span", { class: "ff-side-label", text: opts.label }),
      opts.live ? UI.el("span", { class: "ff-live-pip", title: T("Shell.SessionRunning") }) : null
    ]);
    if (opts.onClick) node.addEventListener("click", (event) => { event.preventDefault(); opts.onClick(); });
    return node;
  }

  async function startSession() {
    try {
      const room = C.state.room || await Api.get("/teams/" + C.state.teamId);
      const session = await Api.post("/sessions", { timerMode: room.studyMode, teamId: C.state.teamId });
      location.href = "/session-room?sessionId=" + session.sessionId;
    } catch (error) { C.fail(error); }
  }

  function renderQuick() {
    const host = $("ws-quick");
    if (!host) return;
    UI.clear(host);
    const view = C.state.view || {};
    const live = C.state.room && C.state.room.activeSession;
    host.appendChild(quickItem({ glyph: "🏠", label: T("Community.TeamHome"), active: view.type === "home", onClick: () => C.openHome() }));
    host.appendChild(quickItem({ glyph: "🧵", label: T("Community.Threads"), onClick: listThreads }));
    host.appendChild(live
      ? quickItem({ glyph: "⏱", label: T("Community.JoinLive"), href: "/session-room?sessionId=" + live.sessionId, live: true })
      : quickItem({ glyph: "⏱", label: T("Community.StartFocus"), onClick: startSession }));
    host.appendChild(quickItem({ glyph: "✅", label: T("Community.SharedTasksSettings"), href: "/team-room?teamId=" + C.state.teamId }));
    host.appendChild(quickItem({ glyph: "📚", label: T("Community.Library"), href: "/library" }));
  }

  function switcherExtras() {
    const channels = C.allChannels().map((channel) => ({
      label: (channel.type === T("Community.Voice") ? "🔊 " : "# ") + channel.name,
      hint: channel.type === T("Community.Voice") ? T("Community.Huddle") : T("Community.Channel"),
      icon: "hash",
      run: () => (channel.type === T("Community.Voice") ? C.voice.toggle(channel) : C.selectChannel(channel.channelId))
    }));
    const people = (C.state.members || []).filter((m) => !C.isMe(m.userId)).map((member) => ({
      label: member.name, hint: T("Community.MessageTeammate"), icon: "teams", run: () => C.openDm(member.userId, member.name)
    }));
    return [{ label: T("Community.TeamHome"), hint: T("Community.Team"), icon: "home", run: () => C.openHome() }].concat(channels, people);
  }

  function teamMenu() {
    const room = C.state.room || {};
    const extras = [{ label: T("Community.TeamHome"), icon: "home", onClick: () => C.openHome() }];
    if (room.inviteLink) extras.push({ label: T("TeamHome.CopyInvite"), icon: "link", onClick: () => window.App.copyText(room.inviteLink, "Invite link copied.") });
    extras.push({ label: T("Community.AddFriend"), icon: "userPlus", onClick: () => window.App.openAddPeople() });
    extras.push({ label: room.isOwner ? T("Community.TeamSettingsRequests") : T("Community.TeamRoomMembers"), icon: "teams", href: "/team-room?teamId=" + C.state.teamId });
    window.TeamsUi.openSwitcher($("ws-team-btn"), C.state.teamId, extras);
  }

  function composeMenu() {
    const items = [];
    if (C.state.isOwner) items.push({ label: T("Community.NewChannel"), icon: "hash", onClick: () => C.createChannelDialog({}) });
    items.push({ label: T("Community.NewTask"), icon: "tasks", onClick: () => window.App.openQuickTask() });
    items.push({ label: T("Community.StartFocus"), icon: "focus", onClick: startSession });
    items.push("-");
    items.push({ label: T("Community.AddFriend"), icon: "userPlus", onClick: () => window.App.openAddPeople() });
    items.push({ label: T("Community.CreateTeam"), icon: "plus", onClick: () => window.TeamsUi.openCreateDialog() });
    items.push({ label: T("Community.JoinTeam"), icon: "search", onClick: () => window.TeamsUi.openJoinDialog() });
    window.App.popover($("ws-compose"), items, { title: T("Common.Create"), align: "right" });
  }

  function renderHeadMembers() {
    const members = C.state.members || [];
    const host = $("ws-head-avatars");
    if (!host) return;
    UI.clear(host);
    members.slice().sort((a, b) => Number(b.isOnline) - Number(a.isOnline)).slice(0, 3).forEach((member) => {
      host.appendChild(UI.avatarElement({ userId: member.userId, name: member.name, avatarUrl: member.avatarUrl }, "avatar-sm"));
    });
    $("ws-head-count").textContent = String(members.length);
    const voice = C.allChannels().find((c) => c.type === T("Community.Voice"));
    const huddle = $("ws-huddle-btn");
    huddle.hidden = !voice;
    if (voice) huddle.textContent = C.voice && C.voice.channelId === voice.channelId ? T("Community.LeaveHuddle") : T("Community.HuddleLabel");
  }

  /* ------------------------------------------------------------------ boot */
  async function loadLayout() {
    C.state.layout = await Api.get(C.teamPath("/channels"));
    C.state.isOwner = C.state.layout.isOwner;
    $("cm-owner-tools").hidden = !C.state.isOwner;
    C.renderSidebar();
    renderHeadMembers();
  }

  function pickInitialView() {
    const hash = location.hash.replace(/^#/, "");
    let wanted = hash || "";
    if (!wanted) { try { wanted = localStorage.getItem("ff_ws_view_" + C.state.teamId) || ""; } catch {} }
    const dmParam = UI.getParam("dm");
    if (dmParam) { C.openDm(dmParam, UI.getParam("name") || ""); return; }
    if (wanted === "home") { C.openHome(); return; }
    const dm = wanted.match(/^dm=(.+)$/);
    if (dm) {
      const userId = decodeURIComponent(dm[1]);
      const member = (C.state.members || []).find((m) => m.userId === userId);
      if (member) { C.openDm(userId, member.name); return; }
    }
    const channelId = Number((wanted.match(/^channel=(\d+)/) || [])[1]);
    const channel = C.channel(channelId) || C.allChannels().find((c) => c.type === T("Community.Text"));
    if (channel && channel.type === T("Community.Text")) C.selectChannel(channel.channelId); else C.openHome();
  }

  function wireEmpty(teamsUi) {
    $("ws-empty-create").addEventListener("click", teamsUi.openCreateDialog);
    $("ws-empty-join").addEventListener("click", teamsUi.openJoinDialog);
    const host = $("ws-empty-pending");
    const render = () => {
      const entries = Object.entries(teamsUi.pending);
      host.hidden = !entries.length;
      UI.clear(host);
      entries.forEach(([id, name]) => {
        const dismiss = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: T("Teams.Dismiss") });
        dismiss.addEventListener("click", () => teamsUi.clearPending(id));
        host.appendChild(UI.el("div", { class: "ws-pending" }, [UI.el("span", { text: (name || "Team " + id) + " — request sent, waiting for the owner" }), dismiss]));
      });
    };
    window.addEventListener("ff:pending-teams", render);
    render();
  }

  async function boot() {
    const status = $("ws-status");
    status.hidden = false;
    const mobileBoot = isPhone();
    const hadTeamParam = new URL(location.href).searchParams.has("teamId");
    const dmParam = UI.getParam("dm");
    const deepView = Boolean(dmParam) || /^#(channel=|dm=|home)/.test(location.hash);
    if (mobileBoot) {
      document.body.dataset.screen = "list";
      document.body.dataset.level = document.body.dataset.rootLevel || "root";
    }
    let teams;
    try { teams = await window.TeamsUi.load(); }
    catch (error) {
      if (mobileBoot) { delete document.body.dataset.screen; document.body.dataset.level = document.body.dataset.rootLevel || "root"; }
      status.replaceChildren(UI.errorBlock(error.message, safeBoot));
      return;
    }

    const action = UI.getParam("action");
    const joinToken = UI.getParam("join");
    const afterBoot = () => {
      if (joinToken) window.TeamsUi.handleInvite(joinToken);
      else if (action === "create") window.TeamsUi.openCreateDialog();
      else if (action === "join") window.TeamsUi.openJoinDialog();
      if (action || joinToken) {
        const url = new URL(location.href);
        url.searchParams.delete("action"); url.searchParams.delete("join");
        history.replaceState(Object.assign({}, history.state || {}), "", url);
      }
    };

    if (!teams.length) {
      status.hidden = true;
      $("ws-empty").hidden = false;
      wireEmpty(window.TeamsUi);
      if (mobileBoot) {
        document.body.dataset.screen = "list";
        document.body.dataset.level = document.body.dataset.rootLevel || "root";
        history.replaceState(Object.assign({}, history.state || {}, { screen: "list" }), "", location.href);
      }
      afterBoot();
      return;
    }

    let teamId = Number(UI.getParam("teamId"));
    if (!teams.some((t) => t.teamId === teamId)) {
      try { teamId = Number(localStorage.getItem(LAST_TEAM_KEY)); } catch { teamId = 0; }
      if (!teams.some((t) => t.teamId === teamId)) teamId = teams[0].teamId;
    }
    C.state.teamId = teamId;
    try { localStorage.setItem(LAST_TEAM_KEY, String(teamId)); } catch {}
    const url = new URL(location.href);
    url.searchParams.set("teamId", String(teamId));
    history.replaceState(null, "", url);

    try {
      const [room, config, voiceState] = await Promise.all([
        Api.get("/teams/" + teamId), Api.get("/community/config"), Api.get(C.teamPath("/voice"))]);
      C.state.config = config;
      C.state.room = room;
      voiceState.forEach((s) => { C.state.voice[s.channelId] = s.participants; });
      $("cm-team-name").textContent = room.teamName;
      document.title = room.teamName + " — Focus Flow";
      await loadLayout();
      await C.loadMembers();
      status.hidden = true;
      $("cm-shell").hidden = false;
      C.mountVoiceUi();
      friendsPanel = C.mountFriends($("cm-right-friends"));
      showRight("members");
      $("cm-right").classList.remove("open");
      $("cm-shell").classList.remove("right-open");
      renderQuick();
      renderHeadMembers();
      C.renderDms();
      if (C.loadConversations) C.loadConversations();
      if (mobileBoot) C.state.mobileSuppressScreen = true;
      pickInitialView();
      if (mobileBoot) C.state.mobileSuppressScreen = false;
      afterBoot();
      if (mobileBoot) {
        const screenName = deepView ? "chat" : hadTeamParam ? "channels" : "list";
        document.body.dataset.screen = screenName;
        document.body.dataset.level = screenName === "list" ? (document.body.dataset.rootLevel || "root") : "detail";
        history.replaceState(Object.assign({}, history.state || {}, { screen: screenName }), "", location.href);
      }
      const connected = await C.hub.start();
      if (!connected) UI.toast(T("Community.LiveUnavailable"), "error");
    } catch (error) {
      if (mobileBoot) { delete document.body.dataset.screen; document.body.dataset.level = document.body.dataset.rootLevel || "root"; }
      status.hidden = false;
      status.replaceChildren(UI.errorBlock(error.message, safeBoot));
    }
  }

  /* ---------------------------------------------------------------- events */
  C.on("LayoutChanged", ({ teamId }) => { if (teamId === C.state.teamId) loadLayout().catch(C.fail); });
  C.on("ConnectionState", (state) => {
    const badge = $("cm-conn");
    badge.textContent = state === "connected" ? "Live" : state === "reconnecting" ? "Reconnecting…" : "Offline";
    badge.className = "badge ws-conn " + (state === "connected" ? "badge-success" : "");
  });
  C.on("Reconnected", () => {
    loadLayout().catch(() => {});
    C.loadMembers();
    if (C.state.view && C.state.view.type === "channel" && C.state.channelId) { const id = C.state.channelId; C.selectChannel(id); }
  });
  C.on("DmUnread", (count) => { const badge = $("cm-dm-badge"); if (badge) { badge.hidden = !count; badge.textContent = String(count); } });
  C.on("MembersRendered", renderHeadMembers);
  C.on(T("Community.Voice"), renderHeadMembers);
  C.on("VoiceSelf", renderHeadMembers);

  document.querySelectorAll("[data-right-tab]").forEach((tab) => tab.addEventListener("click", () => showRight(tab.dataset.rightTab)));
  $("cm-threads-btn").addEventListener("click", listThreads);
  $("cm-ai-recap").addEventListener("click", openAiRecap);
  $("cm-my-report").addEventListener("click", openMySpamReport);
  $("cm-thread-close").addEventListener("click", closeThread);
  $("cm-spam-btn").addEventListener("click", () => C.openSpamLog());
  $("cm-sidebar-toggle").addEventListener("click", () => {
    if (isPhone()) MobileNav.Screens.back();
    else $("cm-shell").classList.toggle("sidebar-open");
  });
  $("cm-right-toggle").addEventListener("click", openMembersSheet);
  $("ws-scrim").addEventListener("click", () => {
    $("cm-shell").classList.remove("sidebar-open", "right-open");
    $("cm-right").classList.remove("open");
  });
  $("ws-members-btn").addEventListener("click", openMembersSheet);
  function showTeamsList() {
    history.replaceState(Object.assign({}, history.state || {}, { screen: "list" }), "", "/teams");
    MobileNav.Screens.reset();
  }
  const backList = $("ws-back-list");
  if (backList) backList.addEventListener("click", showTeamsList);
  if (isPhone()) {
    const toggle = $("cm-sidebar-toggle");
    if (toggle) { toggle.textContent = "←"; toggle.setAttribute("aria-label", T("Community.BackToChannels")); }
    MobileNav.onSwipe(document.querySelector(".cm-main"), {
      edge: 24,
      right: () => { if (document.body.dataset.screen === "chat") MobileNav.Screens.back(); }
    });
    MobileNav.onSwipe($("ws-sidebar"), {
      edge: 24,
      right: () => { if (document.body.dataset.screen === "channels") showTeamsList(); }
    });
  }
  $("ws-huddle-btn").addEventListener("click", () => {
    const voice = C.allChannels().find((c) => c.type === T("Community.Voice"));
    if (voice) C.voice.toggle(voice);
  });
  $("ws-team-btn").addEventListener("click", (event) => { event.stopPropagation(); teamMenu(); });
  $("ws-compose").addEventListener("click", (event) => { event.stopPropagation(); composeMenu(); });
  $("ws-search").addEventListener("click", () => window.App.openQuickSwitcher(switcherExtras()));
  document.addEventListener("keydown", (event) => {
    // Ctrl/Cmd+K is handled by the shell; here we just add this team's channels and people to it.
    if ((event.ctrlKey || event.metaKey) && String(event.key).toLowerCase() === "k" && !document.querySelector(".ff-qs")) {
      event.preventDefault();
      event.stopImmediatePropagation();
      window.App.openQuickSwitcher(switcherExtras());
    }
  }, true);
  $("ws-dms-head").addEventListener("click", () => {
    const body = $("ws-dms");
    body.hidden = !body.hidden;
    $("ws-dms-head").setAttribute("aria-expanded", String(!body.hidden));
    $("ws-dms-head").querySelector(".ff-caret").classList.toggle("closed", body.hidden);
  });

  /* ------------------------------------------------------ right pane width */
  // The details pane width is the user's, so it is remembered per user id and
  // survives a reload. Drag the grip on the pane's inner edge, or focus it and
  // use the arrow keys; a double-click goes back to the default width.
  const RIGHT_MIN = 260;
  const RIGHT_MAX = 640;
  const RIGHT_DEFAULT = 308;
  const MAIN_MIN = 420;
  const WIDE_QUERY = "(min-width: 1101px)";
  let rightPreferred = RIGHT_DEFAULT;

  const isRtl = () => document.documentElement.dir === "rtl";
  const rightKey = () => "ff_right_w:" + ((C.me() && C.me().userId) || "anon");

  function readRightWidth() {
    try {
      const value = Math.round(Number(localStorage.getItem(rightKey())));
      return value >= RIGHT_MIN && value <= RIGHT_MAX ? value : null;
    } catch (error) { return null; }
  }

  function saveRightWidth(width) {
    try { localStorage.setItem(rightKey(), String(Math.round(width))); } catch (error) { /* storage can be blocked */ }
  }

  function clampRightWidth(width) {
    const shell = $("cm-shell");
    const shellWidth = shell ? shell.getBoundingClientRect().width : 0;
    if (!shellWidth) return Math.round(width);
    const left = parseFloat(getComputedStyle(shell).getPropertyValue("--ff-side-w")) || 264;
    const ceiling = Math.min(RIGHT_MAX, Math.max(RIGHT_MIN, shellWidth - left - MAIN_MIN));
    return Math.max(RIGHT_MIN, Math.min(Math.round(width), ceiling));
  }

  function applyRightWidth(width) {
    const shell = $("cm-shell");
    if (shell) shell.style.setProperty("--ff-right-w", clampRightWidth(width) + "px");
  }

  // The user id is what keys the stored width, so re-read it whenever it
  // changes: the first paint can happen before the signed-in user is known.
  let rightKeyUsed = null;
  function syncRightWidth() {
    const key = rightKey();
    if (key !== rightKeyUsed) {
      rightKeyUsed = key;
      const stored = readRightWidth();
      if (stored) rightPreferred = stored;
    }
    applyRightWidth(rightPreferred);
  }

  function mountRightGrip() {
    const panel = $("cm-right");
    if (!panel || panel.querySelector(".ff-right-grip")) return;
    const label = T("Teams.ResizePanel");
    const grip = UI.el("div", {
      class: "ff-right-grip", role: "separator", tabindex: "0",
      "aria-orientation": "vertical", "aria-label": label, title: label
    });
    panel.appendChild(grip);

    let dragging = false;
    let startX = 0;
    let startWidth = 0;
    const panelWidth = () => Math.round(panel.getBoundingClientRect().width);
    const isWide = () => window.matchMedia(WIDE_QUERY).matches;

    const stop = (event) => {
      if (!dragging) return;
      dragging = false;
      grip.classList.remove("dragging");
      document.body.classList.remove("ff-right-dragging");
      if (event && event.pointerId !== undefined && grip.hasPointerCapture(event.pointerId)) grip.releasePointerCapture(event.pointerId);
      rightPreferred = panelWidth();
      saveRightWidth(rightPreferred);
    };

    grip.addEventListener("pointerdown", (event) => {
      if (!isWide() || event.button !== 0) return;
      dragging = true;
      startX = event.clientX;
      startWidth = panelWidth();
      grip.classList.add("dragging");
      document.body.classList.add("ff-right-dragging");
      try { grip.setPointerCapture(event.pointerId); } catch (error) { /* older browsers */ }
      event.preventDefault();
    });
    grip.addEventListener("pointermove", (event) => {
      if (!dragging) return;
      applyRightWidth(startWidth + (event.clientX - startX) * (isRtl() ? 1 : -1));
    });
    grip.addEventListener("pointerup", stop);
    grip.addEventListener("pointercancel", stop);
    grip.addEventListener("dblclick", () => {
      rightPreferred = RIGHT_DEFAULT;
      applyRightWidth(rightPreferred);
      saveRightWidth(rightPreferred);
    });
    grip.addEventListener("keydown", (event) => {
      if (event.key !== "ArrowLeft" && event.key !== "ArrowRight") return;
      event.preventDefault();
      const step = event.shiftKey ? 48 : 16;
      const grows = (event.key === "ArrowLeft") !== isRtl();
      rightPreferred = clampRightWidth(panelWidth() + (grows ? step : -step));
      applyRightWidth(rightPreferred);
      saveRightWidth(rightPreferred);
    });
  }

  function initRightPane() {
    rightPreferred = readRightWidth() || RIGHT_DEFAULT;
    syncRightWidth();
    mountRightGrip();
    // The tab row tightens when the pane is narrow, so "Members 2" stays on one
    // line instead of breaking into two.
    const pane = $("cm-right");
    if (pane && window.ResizeObserver) {
      const syncPane = () => pane.classList.toggle("ff-pane-tight", pane.getBoundingClientRect().width < 320);
      syncPane();
      new ResizeObserver(syncPane).observe(pane);
    }
    // The shell is hidden until the team loads, so follow its real width: this
    // re-applies the remembered width once it is measurable and keeps it inside
    // the window when the window itself changes size.
    const shell = $("cm-shell");
    if (shell && window.ResizeObserver) {
      let last = 0;
      new ResizeObserver((entries) => {
        const width = Math.round(entries[0].contentRect.width);
        if (!width || width === last) return;
        last = width;
        syncRightWidth();
      }).observe(shell);
    }
  }
  initRightPane();

  // Any failure replaces the loader with an error and a retry button.
  async function safeBoot() {
    try { await boot(); }
    catch (error) {
      delete document.body.dataset.screen;
      const status = $("ws-status");
      status.hidden = false;
      status.replaceChildren(UI.errorBlock(error.message, safeBoot));
    }
  }
  safeBoot();
})();
