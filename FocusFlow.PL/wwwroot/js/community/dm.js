/* Direct messages, Slack style: a sidebar list (teammates + friends + recent chats) and a DM pane in the main area. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }
  const C = window.Community;
  const $ = (id) => document.getElementById(id);
  const LIMIT_COLLAPSED = 8;

  let conversations = [];
  let blockedPeers = new Set();
  let showAll = false;
  let active = null; // { peerId, name, draw }

  C.state.dmUnread = {};

  const convFor = (userId) => conversations.find((c) => c.peerId === userId) || null;

  /** Everybody the user can message, deduplicated: teammates, friends and past conversations. */
  function allPeople() {
    const map = new Map();
    const put = (userId, patch) => {
      if (!userId || C.isMe(userId)) return;
      map.set(userId, Object.assign({ userId, name: T("Dm.Unknown"), avatarUrl: null, isOnline: false }, map.get(userId) || {}, patch));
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

  const people = () => allPeople().filter((person) => !blockedPeers.has(person.userId));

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
        UI.el("span", { class: "ff-side-label", text: showAll ? T("Dm.ShowFewer") : T("Dm.ShowAll", list.length) })
      ]);
      more.addEventListener("click", () => { showAll = !showAll; C.renderDms(); });
      host.appendChild(more);
    }
    if (!list.length) host.appendChild(UI.el("p", { class: "ff-side-empty", text: T("Dm.Nobody") }));
    if (blockedPeers.size) {
      host.appendChild(UI.el("div", { class: "ff-side-heading", text: T("Dm.Blocked") }));
      const blockedPeople = allPeople().filter((p) => blockedPeers.has(p.userId));
      blockedPeople.forEach((person) => {
        const row = UI.el("div", { class: "ff-side-item ff-dm blocked" }, [
          UI.el("span", { class: "ff-side-ico" }, UI.avatarElement({ userId: person.userId, name: person.name, avatarUrl: person.avatarUrl }, "avatar-sm")),
          UI.el("span", { class: "ff-side-label", text: person.name })
        ]);
        const unblock = UI.el("button", { type: "button", class: "btn btn-ghost btn-sm", text: T("Dm.Unblock") });
        unblock.addEventListener("click", () => unblockPeer(person.userId, person.name));
        row.appendChild(unblock);
        host.appendChild(row);
      });
    }
    const add = UI.el("button", { type: "button", class: "ff-side-item ff-add" }, [
      UI.el("span", { class: "ff-side-ico", text: "+" }), UI.el("span", { class: "ff-side-label", text: T("Dm.AddFriendById") })
    ]);
    add.addEventListener("click", () => window.App.openAddPeople());
    host.appendChild(add);
    C.emit("DmUnread", totalUnread());
  };

  async function unblockPeer(peerId, name) {
    try {
      await Api.del("/dm/" + encodeURIComponent(peerId) + "/block");
      blockedPeers.delete(peerId);
      C.renderDms();
      UI.toast(T("Dm.Unblocked", name), "success");
    } catch (error) { C.fail(error); }
  }

  async function loadConversations() {
    try {
      const [rows, blocked] = await Promise.all([Api.get("/dm"), Api.get("/dm/blocks")]);
      conversations = rows;
      blockedPeers = new Set(blocked);
      if (active && blockedPeers.has(active.peerId)) active.destroy();
      conversations.forEach((c) => {
        // Do not resurrect a count for the chat that is open right now.
        C.state.dmUnread[c.peerId] = active && active.peerId === c.peerId ? 0 : c.unreadCount;
      });
      C.renderDms();
    } catch { /* the sidebar still works without recent chats */ }
  }

  const peerFor = (message) => C.isMe(message.senderId) ? message.recipientId : message.senderId;

  function reactionRow(message) {
    const row = UI.el("div", { class: "cm-reactions" });
    (message.reactions || []).forEach((reaction) => {
      const mine = reaction.userIds.some(C.isMe);
      const chip = UI.el("button", {
        type: "button", class: "cm-reaction" + (mine ? " mine" : ""),
        title: reaction.userIds.length + (reaction.userIds.length === 1 ? " person" : " people")
      }, [UI.el("span", { text: reaction.emoji }), UI.el("span", { class: "cm-reaction-count", text: String(reaction.userIds.length) })]);
      chip.addEventListener("click", () => toggleReaction(message, reaction.emoji));
      row.appendChild(chip);
    });
    return row;
  }

  async function toggleReaction(message, emoji) {
    try {
      await Api.post("/dm/" + encodeURIComponent(peerFor(message)) + "/messages/" + message.directMessageId + "/reactions", { emoji });
    } catch (error) { C.fail(error); }
  }

  function messageRow(message, view) {
    const mine = C.isMe(message.senderId);
    const name = mine ? (C.me().fullName || C.me().name || T("Dm.You")) : message.senderName;
    const body = message.isDeleted
      ? UI.el("div", { class: "cm-body cm-deleted", text: T("Chat.Deleted") })
      : UI.el("div", { class: "cm-body" }, C.richText(message.content));
    const attachment = !message.isDeleted && window.ChatAttachments ? ChatAttachments.render(message) : null;
    const bar = UI.el("div", { class: "cm-actions", role: "toolbar", "aria-label": T("Chat.MessageActions") });
    const main = UI.el("div", { class: "cm-msg-main" }, [
      UI.el("div", { class: "cm-msg-head" }, [
        UI.el("span", { class: "cm-author" + (mine ? " me" : ""), text: mine ? T("Dm.You") : name }),
        UI.el("span", { class: "cm-time", text: C.formatWhen(message.sentAt) + (mine && message.readAt ? T("Dm.Seen") : "") }),
        message.editedAt && !message.isDeleted ? UI.el("span", { class: "cm-edited", text: T("Chat.Edited") }) : null
      ]),
      body,
      attachment,
      !message.isDeleted && message.reactions && message.reactions.length ? reactionRow(message) : null
    ]);
    const el = UI.el("div", { class: "cm-msg ws-dm-msg", dataset: { id: String(message.directMessageId) } }, [
      UI.avatarElement({ userId: message.senderId, name, avatarUrl: message.senderAvatarUrl }, "avatar-sm"),
      main,
      message.isDeleted ? null : bar
    ]);
    if (!message.isDeleted) attachActions(message, view, el, bar);
    return el;
  }

  /** Everything the ⋯ menu offers on a direct message. */
  function menuItems(message, view, ctx) {
    const mine = C.isMe(message.senderId);
    const text = (message.content || "").trim() || message.attachmentName || "";
    return [
      { icon: "😊", label: T("Chat.AddReaction"), onSelect: () => C.pickEmoji(ctx.row || ctx.trigger, (emoji) => toggleReaction(message, emoji)) },
      { icon: "⧉", label: T("Chat.CopyText"), hidden: !text, onSelect: () => window.App.copyText(text, T("Chat.MessageCopied")) },
      { separator: true },
      { icon: "✎", label: T("Chat.EditMessage"), hidden: !mine, onSelect: () => beginEdit(message, view) },
      { icon: "🗑", label: T("Chat.DeleteMessage"), danger: true, hidden: !mine, onSelect: () => removeMessage(message) },
      { separator: true, hidden: mine },
      { icon: "🚫", label: T("Dm.BlockUser"), hidden: mine, onSelect: () => askBlock(peerFor(message), message) },
      { icon: "🚩", label: T("Report.Title"), hidden: mine, onSelect: () => C.reportMessage("DirectMessage", message.directMessageId) }
    ];
  }

  function attachActions(message, view, row, host) {
    C.msgMenu.attach({
      row,
      host,
      onReact: (anchor) => C.pickEmoji(anchor, (emoji) => toggleReaction(message, emoji)),
      items: (ctx) => menuItems(message, view, ctx)
    });
  }

  function askBlock(peerId, message) {
    const person = allPeople().find((p) => p.userId === peerId);
    const name = person ? person.name : message.senderName || "this user";
    const body = UI.el("div", null, [
      UI.el("p", { class: "muted", text: T("Dm.BlockConfirm", name) })
    ]);
    UI.modal({
      title: T("Dm.BlockUser"),
      body,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Dm.BlockOnly"), className: "btn-primary",
          onClick: async ({ button }) => {
            UI.setLoading(button, true, "…");
            try {
              await Api.post("/dm/" + encodeURIComponent(peerId) + "/block", {});
              blockedPeers.add(peerId);
              if (active && active.peerId === peerId) active.destroy();
              C.renderDms();
              UI.toast(T("Dm.BlockedToast", name), "success");
            } catch (error) { C.fail(error); UI.setLoading(button, false); return false; }
          }
        },
        {
          label: T("Dm.BlockAndReport"), className: "btn-danger",
          onClick: async ({ button }) => {
            UI.setLoading(button, true, "…");
            try {
              await Api.post("/dm/" + encodeURIComponent(peerId) + "/block", {});
              blockedPeers.add(peerId);
              if (active && active.peerId === peerId) active.destroy();
              C.renderDms();
              UI.setLoading(button, false);
              C.reportMessage("DirectMessage", message.directMessageId);
            } catch (error) { C.fail(error); UI.setLoading(button, false); return false; }
          }
        }
      ]
    });
  }

  async function removeMessage(message) {
    const ok = await UI.confirmDialog({ title: T("Dm.DeleteTitle"), message: T("Dm.DeleteConfirm"), confirmLabel: T("Common.Delete") });
    if (!ok) return;
    try { await Api.del("/dm/" + encodeURIComponent(peerFor(message)) + "/messages/" + message.directMessageId); }
    catch (error) { C.fail(error); }
  }

  function beginEdit(message, view) {
    const row = view.messages.get(message.directMessageId);
    if (!row) return;
    const body = row.el.querySelector(".cm-body");
    const field = UI.el("textarea", { class: "cm-input cm-edit", rows: "2", maxlength: String(C.state.config.maxMessageLength || 2000) });
    field.value = message.content;
    const save = UI.el("button", { type: "button", class: "btn btn-primary btn-sm", text: T("Chat.Save") });
    const cancel = UI.el("button", { type: "button", class: "btn btn-ghost btn-sm", text: T("Common.Cancel") });
    const box = UI.el("div", { class: "cm-edit-box" }, [field, UI.el("div", { class: "cm-edit-actions" }, [save, cancel])]);
    body.replaceWith(box);
    field.focus();
    cancel.addEventListener("click", () => view.upsert(message));
    const submit = async () => {
      const content = field.value.trim();
      if (!content) return;
      UI.setLoading(save, true, "…");
      try {
        await Api.patch("/dm/" + encodeURIComponent(peerFor(message)) + "/messages/" + message.directMessageId, { content });
      } catch (error) { C.fail(error); UI.setLoading(save, false); }
    };
    save.addEventListener("click", submit);
    field.addEventListener("keydown", (event) => {
      if (event.key === "Enter" && !event.shiftKey) { event.preventDefault(); submit(); }
      if (event.key === "Escape") view.upsert(message);
    });
  }

  function introBlock(peerId, name) {
    const status = C.friendStatus ? C.friendStatus(peerId) : "none";
    const actions = [];
    if (status === "none") {
      const add = UI.el("button", { type: "button", class: "btn btn-sm btn-primary", text: T("People.SendFriendRequestTitle") });
      add.addEventListener("click", async () => {
        add.disabled = true;
        try { await window.App.sendFriendRequest(peerId); UI.toast(T("Dm.FriendRequestSentTo", name), "success"); add.textContent = T("Dm.RequestSent"); if (C.refreshFriends) C.refreshFriends(); }
        catch (error) { add.disabled = false; C.fail(error); }
      });
      actions.push(add);
    } else {
      actions.push(UI.el("span", { class: "ws-friend-tag" + (status === "friend" ? "" : " pending"), text: status === "friend" ? T("Dm.IsFriend") : status === "pending-in" ? T("Dm.WantsFriends") : T("Dm.RequestPending") }));
    }
    const copy = UI.el("button", { type: "button", class: "btn btn-sm", text: T("Dm.CopyId") });
    copy.addEventListener("click", () => window.App.copyText(peerId, T("Dm.IdCopied")));
    actions.push(copy);
    return UI.el("div", { class: "ws-dm-intro" }, [
      UI.avatarElement({ userId: peerId, name }, "avatar-lg"),
      UI.el("h3", { text: name }),
      UI.el("p", { class: "small muted", text: T("Dm.StartOfConversation", name) }),
      UI.el("div", { class: "ws-dm-intro-actions" }, actions)
    ]);
  }

  function createDmView(peerId, name) {
    const list = UI.el("div", { class: "cm-messages ws-dm-list", "aria-live": "polite" });
    const input = UI.el("textarea", { class: "cm-input", rows: "1", maxlength: String(C.state.config.maxMessageLength || 2000), placeholder: T("Dm.MessagePlaceholder", name), "aria-label": T("Dm.DirectMessage") });
    const emoji = UI.el("button", { type: "button", class: "btn btn-ghost cm-composer-btn", "aria-label": T("Chat.Emoji"), text: "😊" });
    const send = UI.el("button", { type: "button", class: "btn btn-primary cm-send", text: T("Chat.Send") });
    const composer = UI.el("div", { class: "cm-composer" }, [emoji, input, send]);
    const attach = window.ChatAttachments ? ChatAttachments.mount(composer, input) : null;
    const root = UI.el("div", { class: "cm-pane ws-dm-pane" }, [list, composer]);
    const view = { root, peerId, name, messages: new Map() };

    view.upsert = (message) => {
      const stick = list.scrollHeight - list.scrollTop - list.clientHeight < 140;
      const existing = view.messages.get(message.directMessageId);
      const el = messageRow(message, view);
      if (existing) {
        existing.el.replaceWith(el);
      } else {
        const next = [...view.messages.values()].find((row) => row.data.directMessageId > message.directMessageId);
        if (next) next.el.before(el); else list.appendChild(el);
      }
      view.messages.set(message.directMessageId, { data: message, el });
      if (!existing && stick) list.scrollTop = list.scrollHeight;
    };
    view.draw = view.upsert;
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
    const label = name || (person && person.name) || T("Dm.DirectMessage");
    const view = createDmView(peerId, label);
    active = view;
    C.state.dmUnread[peerId] = 0;
    C.mountView(view, { type: "dm", title: T("Dm.Title", label), topic: person && person.isOnline ? T("Dm.OnlineNow") : T("Dm.DirectMessage"), threads: false, hash: "dm=" + encodeURIComponent(peerId) });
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
      UI.toast(T("Dm.NewMessageFrom", message.senderName), "info");
    }
    loadConversations();
  });
  C.on("DirectMessageUpdated", (message) => {
    const peerId = peerFor(message);
    if (active && active.peerId === peerId) active.upsert(message);
    loadConversations();
  });
  C.on("DirectMessagesRead", loadConversations);
  C.on("DirectMessagesChanged", loadConversations);
  C.on("PresenceChanged", C.renderDms);
  C.on("MembersRendered", C.renderDms);
  C.on("FriendsLoaded", () => { if (active && active.refreshIntro) active.refreshIntro(); C.renderDms(); });
  C.on("Reconnected", loadConversations);

  C.loadConversations = loadConversations;
})();
