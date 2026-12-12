/* Direct messages, Slack style: a sidebar list (teammates + friends + recent chats) and a DM pane in the main area. */
(function () {
  "use strict";
  const C = window.Community;
  const $ = (id) => document.getElementById(id);
  const LIMIT_COLLAPSED = 8;

  let conversations = [];
  let showAll = false;
  let active = null; // { peerId, name, draw }

  C.state.dmUnread = {};

  const convFor = (userId) => conversations.find((c) => c.peerId === userId) || null;

  /** Everybody the user can message, deduplicated: teammates, friends and past conversations. */
  function people() {
    const map = new Map();
    const put = (userId, patch) => {
      if (!userId || C.isMe(userId)) return;
      map.set(userId, Object.assign({ userId, name: "Unknown", avatarUrl: null, isOnline: false }, map.get(userId) || {}, patch));
    };
    (C.state.members || []).forEach((m) => put(m.userId, { name: m.name, avatarUrl: m.avatarUrl, isOnline: m.isOnline, teammate: true }));
    const friends = C.state.friendOverview ? C.state.friendOverview.friends : [];
    friends.forEach((f) => put(f.userId, { name: f.name, avatarUrl: f.avatarUrl, isOnline: f.isOnline, friend: true }));
    conversations.forEach((c) => put(c.peerId, { name: c.peerName, avatarUrl: c.peerAvatarUrl, isOnline: c.peerOnline }));
    return [...map.values()].map((p) => {
      const conv = convFor(p.userId);
      return Object.assign(p, { unread: C.state.dmUnread[p.userId] || 0, lastAt: conv && conv.lastMessageAt ? new Date(conv.lastMessageAt).getTime() : 0 });
    }).sort((a, b) =>
      (b.unread > 0) - (a.unread > 0) ||
      b.lastAt - a.lastAt ||
      Number(b.isOnline) - Number(a.isOnline) ||
      a.name.localeCompare(b.name));
  }

  function totalUnread() {
    return Object.values(C.state.dmUnread).reduce((sum, n) => sum + n, 0);
  }

  C.renderDms = function () {
    const host = $("ws-dms");
    if (!host) return;
    UI.clear(host);
    const list = people();
    const shown = showAll ? list : list.slice(0, LIMIT_COLLAPSED);
    shown.forEach((person) => {
      const isActive = active && active.peerId === person.userId;
      const avatar = UI.el("span", { class: "ff-dm-avatar" }, [
        UI.avatarElement({ userId: person.userId, name: person.name, avatarUrl: person.avatarUrl }, "avatar-sm"),
        UI.el("span", { class: "ff-presence" + (person.isOnline ? " on" : "") })
      ]);
      const row = UI.el("button", { type: "button", class: "ff-side-item ff-dm" + (isActive ? " active" : "") + (person.unread ? " unread" : "") }, [
        UI.el("span", { class: "ff-side-ico" }, avatar),
        UI.el("span", { class: "ff-side-label", text: person.name }),
        person.unread ? UI.el("span", { class: "ff-side-badge", text: person.unread > 99 ? "99+" : String(person.unread) }) : null
      ]);
      row.addEventListener("click", () => C.openDm(person.userId, person.name));
      host.appendChild(row);
    });
    if (list.length > LIMIT_COLLAPSED) {
      const more = UI.el("button", { type: "button", class: "ff-side-item ff-add" }, [
        UI.el("span", { class: "ff-side-ico", text: showAll ? "−" : "+" }),
        UI.el("span", { class: "ff-side-label", text: showAll ? "Show fewer" : "Show all " + list.length })
      ]);
      more.addEventListener("click", () => { showAll = !showAll; C.renderDms(); });
      host.appendChild(more);
    }
    if (!list.length) host.appendChild(UI.el("p", { class: "ff-side-empty", text: "Nobody to message yet. Invite teammates or add a friend by ID." }));
    const add = UI.el("button", { type: "button", class: "ff-side-item ff-add" }, [
      UI.el("span", { class: "ff-side-ico", text: "+" }), UI.el("span", { class: "ff-side-label", text: "Add friend by ID" })
    ]);
    add.addEventListener("click", () => window.App.openAddPeople());
    host.appendChild(add);
    C.emit("DmUnread", totalUnread());
  };

  async function loadConversations() {
    try {
      conversations = await Api.get("/dm");
      conversations.forEach((c) => {
        // Do not resurrect a count for the chat that is open right now.
        C.state.dmUnread[c.peerId] = active && active.peerId === c.peerId ? 0 : c.unreadCount;
      });
      C.renderDms();
    } catch { /* the sidebar still works without recent chats */ }
  }

  function messageRow(message) {
    const mine = C.isMe(message.senderId);
    const name = mine ? (C.me().fullName || C.me().name || "You") : message.senderName;
    const attachment = window.ChatAttachments ? ChatAttachments.render(message) : null;
    return UI.el("div", { class: "cm-msg ws-dm-msg", dataset: { id: String(message.directMessageId) } }, [
      UI.avatarElement({ userId: message.senderId, name }, "avatar-sm"),
      UI.el("div", { class: "cm-msg-main" }, [
        UI.el("div", { class: "cm-msg-head" }, [
          UI.el("span", { class: "cm-author" + (mine ? " me" : ""), text: mine ? "You" : name }),
          UI.el("span", { class: "cm-time", text: C.formatWhen(message.sentAt) + (mine && message.readAt ? " · Seen" : "") })
        ]),
        UI.el("div", { class: "cm-body" }, C.richText(message.content)),
        attachment
      ])
    ]);
  }

  function introBlock(peerId, name) {
    const status = C.friendStatus ? C.friendStatus(peerId) : "none";
    const actions = [];
    if (status === "none") {
      const add = UI.el("button", { type: "button", class: "btn btn-sm btn-primary", text: "Send friend request" });
      add.addEventListener("click", async () => {
        add.disabled = true;
        try { await window.App.sendFriendRequest(peerId); UI.toast("Friend request sent to " + name + ".", "success"); add.textContent = "Request sent"; if (C.refreshFriends) C.refreshFriends(); }
        catch (error) { add.disabled = false; C.fail(error); }
      });
      actions.push(add);
    } else {
      actions.push(UI.el("span", { class: "ws-friend-tag" + (status === "friend" ? "" : " pending"), text: status === "friend" ? "Friends ✓" : status === "pending-in" ? "Wants to be friends" : "Request pending" }));
    }
    const copy = UI.el("button", { type: "button", class: "btn btn-sm", text: "Copy ID" });
    copy.addEventListener("click", () => window.App.copyText(peerId, "ID copied."));
    actions.push(copy);
    return UI.el("div", { class: "ws-dm-intro" }, [
      UI.avatarElement({ userId: peerId, name }, "avatar-lg"),
      UI.el("h3", { text: name }),
      UI.el("p", { class: "small muted", text: "This is the start of your direct messages with " + name + "." }),
      UI.el("div", { class: "ws-dm-intro-actions" }, actions)
    ]);
  }

  function createDmView(peerId, name) {
    const list = UI.el("div", { class: "cm-messages ws-dm-list", "aria-live": "polite" });
    const input = UI.el("textarea", { class: "cm-input", rows: "1", maxlength: String(C.state.config.maxMessageLength || 2000), placeholder: "Message " + name, "aria-label": "Direct message" });
    const emoji = UI.el("button", { type: "button", class: "btn btn-ghost cm-composer-btn", "aria-label": "Insert emoji", text: "😊" });
    const send = UI.el("button", { type: "button", class: "btn btn-primary cm-send", text: "Send" });
    const composer = UI.el("div", { class: "cm-composer" }, [emoji, input, send]);
    const attach = window.ChatAttachments ? ChatAttachments.mount(composer, input) : null;
    const root = UI.el("div", { class: "cm-pane ws-dm-pane" }, [list, composer]);
    const view = { root, peerId, name };

    view.draw = (message) => {
      if (list.querySelector('[data-id="' + message.directMessageId + '"]')) return;
      const stick = list.scrollHeight - list.scrollTop - list.clientHeight < 140;
      list.appendChild(messageRow(message));
      if (stick) list.scrollTop = list.scrollHeight;
    };
    view.destroy = () => { if (active === view) active = null; root.remove(); };
    view.focus = () => input.focus();

    async function submit() {
      const content = input.value.trim();
      const file = attach ? attach.file() : null;
      if (!content && !file) return;
      send.disabled = true;
      try {
        const uploaded = file ? await ChatAttachments.upload(file) : null;
        const body = { content };
        if (uploaded) {
          body.attachmentUrl = uploaded.url;
          body.attachmentName = uploaded.name;
          body.attachmentKind = uploaded.kind;
        }
        const message = await Api.post("/dm/" + encodeURIComponent(peerId) + "/messages", body);
        input.value = "";
        if (attach) attach.clear();
        view.draw(message);
        list.scrollTop = list.scrollHeight;
        loadConversations();
      } catch (error) { C.fail(error); } finally { send.disabled = false; input.focus(); }
    }
    send.addEventListener("click", submit);
    emoji.addEventListener("click", () => C.pickEmoji(emoji, (e) => { input.value += e; input.focus(); }));
    input.addEventListener("keydown", (event) => { if (event.key === "Enter" && !event.shiftKey) { event.preventDefault(); submit(); } });

    let intro = introBlock(peerId, name);
    list.appendChild(intro);
    view.refreshIntro = () => { const next = introBlock(peerId, name); intro.replaceWith(next); intro = next; };
    Api.get("/dm/" + encodeURIComponent(peerId) + "/messages?limit=50").then((page) => {
      page.forEach(view.draw);
      list.scrollTop = list.scrollHeight;
      Api.post("/dm/" + encodeURIComponent(peerId) + "/read").then(loadConversations).catch(() => {});
    }).catch(C.fail);
    return view;
  }

  C.openDm = function (peerId, name) {
    if (!peerId || C.isMe(peerId)) return;
    const person = people().find((p) => p.userId === peerId);
    const label = name || (person && person.name) || "Direct message";
    const view = createDmView(peerId, label);
    active = view;
    C.state.dmUnread[peerId] = 0;
    C.mountView(view, { type: "dm", title: "@ " + label, topic: person && person.isOnline ? "Online now" : "Direct message", threads: false, hash: "dm=" + encodeURIComponent(peerId) });
    C.renderDms();
    view.focus();
  };

  C.on("ViewChanged", (view) => {
    if (view && view.type !== "dm" && active) active = null;
    C.renderDms();
  });

  C.on("DirectMessageReceived", (message) => {
    const peerId = C.isMe(message.senderId) ? message.recipientId : message.senderId;
    if (active && active.peerId === peerId) {
      active.draw(message);
      if (!C.isMe(message.senderId)) Api.post("/dm/" + encodeURIComponent(peerId) + "/read").catch(() => {});
      return;
    }
    if (!C.isMe(message.senderId)) {
      C.state.dmUnread[peerId] = (C.state.dmUnread[peerId] || 0) + 1;
      UI.toast("New message from " + message.senderName, "info");
    }
    loadConversations();
  });
  C.on("DirectMessagesRead", loadConversations);
  C.on("PresenceChanged", C.renderDms);
  C.on("MembersRendered", C.renderDms);
  C.on("FriendsLoaded", () => { if (active && active.refreshIntro) active.refreshIntro(); C.renderDms(); });
  C.on("Reconnected", loadConversations);

  C.loadConversations = loadConversations;
})();
