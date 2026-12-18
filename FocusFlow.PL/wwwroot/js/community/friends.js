/* Friends, friend requests and private messages. Mounted inside the community side panel and on /friends. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }
  const C = window.Community;

  C.mountFriends = function (container) {
    const state = { tab: "friends", overview: { friends: [], requests: [] }, conversations: [], nickname: null, dm: null };
    const root = UI.el("div", { class: "cm-friends" });
    container.appendChild(root);

    const unreadTotal = () => state.conversations.reduce((sum, c) => sum + c.unreadCount, 0);

    async function loadAll() {
      try {
        const [overview, conversations, nickname] = await Promise.all([Api.get("/friends"), Api.get("/dm"), Api.get("/friends/nickname")]);
        state.overview = overview; state.conversations = conversations; state.nickname = nickname.nickname;
        C.state.friendOverview = overview;
        C.state.conversations = conversations;
        render();
        C.emit("FriendsLoaded", overview);
      } catch (error) { C.fail(error); }
    }

    function nicknameBlock() {
      const edit = UI.el("button", { type: "button", class: "btn btn-ghost btn-sm", text: T("Friends.Change") });
      edit.addEventListener("click", () => {
        const input = UI.el("input", { class: "input", type: "text", maxlength: "32", value: state.nickname || "" });
        const form = UI.el("form", null, [UI.field(T("Friends.Nickname"), input, T("Friends.NicknameHint"))]);
        form.addEventListener("submit", (event) => event.preventDefault());
        UI.modal({
          title: T("Friends.YourNickname"), body: form,
          actions: [{ label: T("Common.Cancel"), className: "btn-ghost" }, {
            label: T("Common.Save"), className: "btn-primary",
            onClick: async ({ button }) => {
              UI.setLoading(button, true, T("Common.Saving"));
              try { const result = await Api.put("/friends/nickname", { nickname: input.value }); state.nickname = result.nickname; render(); }
              catch (error) { C.fail(error); UI.setLoading(button, false); return false; }
            }
          }]
        });
      });
      const copy = UI.el("button", { type: "button", class: "btn btn-ghost btn-sm", text: T("Members.CopyId") });
      copy.addEventListener("click", () => window.App.copyText(String(C.me().userId), T("Friends.IdCopied")));
      const link = UI.el("button", { type: "button", class: "btn btn-primary btn-sm", text: T("Members.CopyLink") });
      link.addEventListener("click", () => window.App.copyText(window.App.friendLink(), T("Friends.LinkCopied")));
      return UI.el("div", { class: "cm-nick" }, [
        UI.el("span", { class: "small muted", text: T("Friends.YourNickname") }),
        UI.el("strong", { text: state.nickname ? "@" + state.nickname : "…" }), edit, copy, link,
        UI.el("div", { class: "cm-myid small muted", title: T("Friends.ShareId") }, [
          T("Friends.IdLabel"), UI.el("code", { text: String(C.me().userId || "") })])]);
    }

    function addForm() {
      const input = UI.el("input", { class: "input", type: "text", placeholder: T("Friends.AddBy"), "aria-label": T("Friends.NicknameOrId"), maxlength: "450" });
      const button = UI.el("button", { type: "submit", class: "btn btn-primary btn-sm", text: T("People.SendRequest") });
      const form = UI.el("form", { class: "cm-add-friend" }, [input, button]);
      form.addEventListener("submit", async (event) => {
        event.preventDefault();
        if (!input.value.trim()) return;
        UI.setLoading(button, true, "…");
        try { await Api.post("/friends/requests", { identifier: input.value }); input.value = ""; UI.toast(T("Friends.RequestSent"), "success"); await loadAll(); }
        catch (error) { C.fail(error); }
        finally { UI.setLoading(button, false); }
      });
      return form;
    }

    function person(entry, buttons) {
      return UI.el("div", { class: "cm-friend" }, [
        UI.el("span", { class: "cm-avatar-wrap" }, [
          UI.avatarElement({ userId: entry.userId, name: entry.name, avatarUrl: entry.avatarUrl }, "avatar-sm"),
          entry.isOnline !== undefined ? UI.el("span", { class: "cm-status-dot" + (entry.isOnline ? " on" : "") }) : null]),
        UI.el("div", { class: "cm-friend-text" }, [UI.el("div", { text: entry.name }), entry.nickname ? UI.el("div", { class: "small muted", text: "@" + entry.nickname }) : null]),
        UI.el("div", { class: "cm-friend-actions" }, buttons)
      ]);
    }
    const btn = (label, cls, handler) => { const b = UI.el("button", { type: "button", class: "btn btn-sm " + cls, text: label }); b.addEventListener("click", handler); return b; };
    const run = async (promise) => { try { await promise; await loadAll(); } catch (error) { C.fail(error); } };

    function friendsTab() {
      const box = UI.el("div");
      if (!state.overview.friends.length) box.appendChild(UI.el("p", { class: "small muted cm-pad", text: T("Friends.NoFriends") }));
      state.overview.friends.forEach((friend) => box.appendChild(person(friend, [
        btn(T("Friends.Message"), "btn-primary", () => openDm(friend.userId, friend.name)),
        btn(T("Friends.Remove"), "btn-ghost", async () => {
          if (await UI.confirmDialog({ title: T("Friends.RemoveTitle"), message: friend.name + T("Friends.RemoveSuffix"), confirmLabel: T("Friends.Remove") })) run(Api.del("/friends/" + friend.friendshipId));
        })])));
      return box;
    }
    function requestsTab() {
      const box = UI.el("div");
      if (!state.overview.requests.length) box.appendChild(UI.el("p", { class: "small muted cm-pad", text: T("Friends.NoPending") }));
      state.overview.requests.forEach((request) => box.appendChild(person(request, request.incoming
        ? [btn(T("Friends.Accept"), "btn-primary", () => run(Api.post("/friends/" + request.friendshipId + "/accept"))), btn(T("Friends.Decline"), "btn-ghost", () => run(Api.post("/friends/" + request.friendshipId + "/decline")))]
        : [UI.el("span", { class: "small muted", text: T("Friends.Sent") }), btn(T("Common.Cancel"), "btn-ghost", () => run(Api.del("/friends/" + request.friendshipId)))])));
      return box;
    }
    function messagesTab() {
      const box = UI.el("div");
      if (!state.conversations.length) box.appendChild(UI.el("p", { class: "small muted cm-pad", text: T("Friends.NoConversations") }));
      state.conversations.forEach((c) => {
        const row = UI.el("div", { class: "cm-friend cm-dm-row", role: "button", tabindex: "0" }, [
          UI.el("span", { class: "cm-avatar-wrap" }, [UI.avatarElement({ userId: c.peerId, name: c.peerName, avatarUrl: c.peerAvatarUrl }, "avatar-sm"), UI.el("span", { class: "cm-status-dot" + (c.peerOnline ? " on" : "") })]),
          UI.el("div", { class: "cm-friend-text" }, [UI.el("div", { text: c.peerName }), UI.el("div", { class: "small muted cm-ellipsis", text: c.lastMessage || "" })]),
          c.unreadCount ? UI.el("span", { class: "cm-unread", text: String(c.unreadCount) }) : null]);
        row.addEventListener("click", () => openDm(c.peerId, c.peerName));
        box.appendChild(row);
      });
      return box;
    }

    function dmView() {
      const dm = state.dm;
      const list = UI.el("div", { class: "cm-messages cm-dm-list" });
      const input = UI.el("textarea", { class: "cm-input", rows: "1", maxlength: "2000", placeholder: T("Dm.MessagePlaceholder", dm.name), "aria-label": T("Friends.PrivateMessage") });
      const send = UI.el("button", { type: "button", class: "btn btn-primary cm-send", text: T("Chat.Send") });
      const emoji = UI.el("button", { type: "button", class: "btn btn-ghost cm-composer-btn", "aria-label": T("Chat.Emoji"), text: "😊" });
      const back = UI.el("button", { type: "button", class: "btn btn-ghost btn-sm", text: T("Friends.Back") });
      back.addEventListener("click", () => { state.dm = null; state.tab = "messages"; loadAll(); });
      const composer = UI.el("div", { class: "cm-composer" }, [emoji, input, send]);
      const attach = window.ChatAttachments ? ChatAttachments.mount(composer, input) : null;
      dm.list = list;
      const rows = new Map();
      const peerPath = (path) => "/dm/" + encodeURIComponent(dm.peerId) + path;

      async function toggleReaction(m, value) {
        try { await Api.post(peerPath("/messages/" + m.directMessageId + "/reactions"), { emoji: value }); }
        catch (error) { C.fail(error); }
      }

      function reactionRow(m) {
        const row = UI.el("div", { class: "cm-reactions" });
        (m.reactions || []).forEach((reaction) => {
          const mine = reaction.userIds.some(C.isMe);
          const chip = UI.el("button", {
            type: "button", class: "cm-reaction" + (mine ? " mine" : ""),
            title: reaction.userIds.length + (reaction.userIds.length === 1 ? " person" : " people")
          }, [UI.el("span", { text: reaction.emoji }), UI.el("span", { class: "cm-reaction-count", text: String(reaction.userIds.length) })]);
          chip.addEventListener("click", () => toggleReaction(m, reaction.emoji));
          row.appendChild(chip);
        });
        return row;
      }

      async function remove(m) {
        const ok = await UI.confirmDialog({ title: "Delete message?", message: "This removes the message from the conversation.", confirmLabel: "Delete" });
        if (!ok) return;
        try {
          await Api.del(peerPath("/messages/" + m.directMessageId));
          upsert(Object.assign({}, m, { isDeleted: true, reactions: [] }));
        } catch (error) { C.fail(error); }
      }

      function edit(m) {
        const entry = rows.get(m.directMessageId);
        C.msgMenu.editInPlace({
          row: entry ? entry.el : null,
          text: m.content,
          maxLength: 2000,
          onSave: async (content) => {
            const updated = await Api.patch(peerPath("/messages/" + m.directMessageId), { content });
            if (updated && updated.directMessageId) upsert(updated);
            else upsert(Object.assign({}, m, { content, editedAt: new Date().toISOString() }));
          },
          onCancel: () => upsert(m)
        });
      }

      function block(m) {
        const peerId = dm.peerId;
        const leave = () => { state.dm = null; state.tab = "messages"; loadAll(); };
        UI.modal({
          title: "Block user",
          body: UI.el("p", { class: "muted", text: "Block " + dm.name + " from direct messaging you? You can undo this later." }),
          actions: [
            { label: T("Common.Cancel"), className: "btn-ghost" },
            {
              label: "Block only", className: "btn-primary",
              onClick: async ({ button }) => {
                UI.setLoading(button, true, "…");
                try {
                  await Api.post("/dm/" + encodeURIComponent(peerId) + "/block", {});
                  UI.toast(dm.name + " is blocked.", "success");
                  leave();
                } catch (error) { C.fail(error); UI.setLoading(button, false); return false; }
              }
            },
            {
              label: "Block + report", className: "btn-danger",
              onClick: async ({ button }) => {
                UI.setLoading(button, true, "…");
                try {
                  await Api.post("/dm/" + encodeURIComponent(peerId) + "/block", {});
                  leave();
                  UI.setLoading(button, false);
                  C.reportMessage("DirectMessage", m.directMessageId);
                } catch (error) { C.fail(error); UI.setLoading(button, false); return false; }
              }
            }
          ]
        });
      }

      function menuItems(m, ctx) {
        const mine = C.isMe(m.senderId);
        const text = (m.content || "").trim() || m.attachmentName || "";
        return [
          { icon: "😊", label: "Add reaction", onSelect: () => C.pickEmoji(ctx.row || ctx.trigger, (value) => toggleReaction(m, value)) },
          { icon: "⧉", label: T("Chat.CopyText"), hidden: !text, onSelect: () => window.App.copyText(text, "Message copied.") },
          { separator: true },
          { icon: "✎", label: "Edit message", hidden: !mine, onSelect: () => edit(m) },
          { icon: "🗑", label: "Delete message", danger: true, hidden: !mine, onSelect: () => remove(m) },
          { separator: true, hidden: mine },
          { icon: "🚫", label: "Block user", hidden: mine, onSelect: () => block(m) },
          { icon: "🚩", label: "Report message", hidden: mine, onSelect: () => C.reportMessage("DirectMessage", m.directMessageId) }
        ];
      }

      function build(m) {
        const mine = C.isMe(m.senderId);
        const attachment = !m.isDeleted && window.ChatAttachments ? ChatAttachments.render(m) : null;
        const body = m.isDeleted
          ? UI.el("div", { class: "cm-bubble cm-deleted", text: "This message was deleted." })
          : UI.el("div", { class: "cm-bubble" }, [m.content ? C.richText(m.content) : null, attachment]);
        const wrap = UI.el("div", { class: "cm-dm-bubble" }, [body]);
        const row = UI.el("div", { class: "cm-dm-msg" + (mine ? " mine" : ""), dataset: { id: String(m.directMessageId) } }, [
          wrap,
          !m.isDeleted && m.reactions && m.reactions.length ? reactionRow(m) : null,
          UI.el("div", { class: "cm-time", text: UI.formatTime(m.sentAt) + (mine && m.readAt ? " · Seen" : "") + (m.editedAt && !m.isDeleted ? " · edited" : "") })]);
        if (!m.isDeleted) {
          C.msgMenu.attach({
            row,
            host: wrap,
            onReact: (anchor) => C.pickEmoji(anchor, (value) => toggleReaction(m, value)),
            items: (ctx) => menuItems(m, ctx)
          });
        }
        return row;
      }

      function upsert(m) {
        const stick = list.scrollHeight - list.scrollTop - list.clientHeight < 140;
        const existing = rows.get(m.directMessageId);
        const el = build(m);
        if (existing) {
          existing.el.replaceWith(el);
        } else {
          const next = [...rows.values()].find((entry) => entry.data.directMessageId > m.directMessageId);
          if (next) next.el.before(el); else list.appendChild(el);
        }
        rows.set(m.directMessageId, { data: m, el });
        if (!existing && stick) list.scrollTop = list.scrollHeight;
      }
      dm.draw = upsert;
      dm.upsert = upsert;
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
          const message = await Api.post(peerPath("/messages"), body);
          input.value = "";
          if (attach) attach.clear();
          upsert(message);
          list.scrollTop = list.scrollHeight;
        }
        catch (error) { C.fail(error); } finally { send.disabled = false; input.focus(); }
      }
      send.addEventListener("click", submit);
      emoji.addEventListener("click", () => C.pickEmoji(emoji, (value) => { input.value += value; input.focus(); }));
      input.addEventListener("keydown", (event) => { if (event.key === "Enter" && !event.shiftKey) { event.preventDefault(); submit(); } });
      Api.get(peerPath("/messages?limit=50")).then((page) => {
        page.forEach(upsert);
        if (!page.length) list.appendChild(UI.el("p", { class: "small muted cm-pad", text: T("Friends.SayHello", dm.name) }));
        list.scrollTop = list.scrollHeight;
        Api.post(peerPath("/read")).then(loadSilently).catch(() => {});
      }).catch(C.fail);
      return UI.el("div", { class: "cm-dm" }, [
        UI.el("div", { class: "cm-dm-head" }, [back, UI.el("strong", { text: dm.name })]), list,
        composer]);
    }

    async function loadSilently() {
      try { state.conversations = await Api.get("/dm"); if (!state.dm) render(); C.emit("DmUnread", unreadTotal()); } catch { /* ignore */ }
    }

    function openDm(peerId, name) {
      if (C.openDm) { C.openDm(peerId, name); return; }
      state.dm = { peerId, name }; render();
    }
    root.openDm = openDm;

    function render() {
      UI.clear(root);
      if (state.dm) { root.appendChild(dmView()); return; }
      const tabs = UI.el("div", { class: "cm-subtabs", role: "tablist" }, [
        ["friends", T("Friends.FriendsCount", state.overview.friends.length)],
        ["requests", T("Friends.Requests") + (state.overview.requests.filter((r) => r.incoming).length ? " (" + state.overview.requests.filter((r) => r.incoming).length + ")" : "")],
        ["messages", T("Friends.Messages") + (unreadTotal() ? " (" + unreadTotal() + ")" : "")]
      ].map(([id, label]) => {
        const tab = UI.el("button", { type: "button", role: "tab", class: "cm-subtab" + (state.tab === id ? " active" : ""), text: label });
        tab.addEventListener("click", () => { state.tab = id; render(); });
        return tab;
      }));
      root.append(nicknameBlock(), addForm(), tabs, state.tab === "friends" ? friendsTab() : state.tab === "requests" ? requestsTab() : messagesTab());
      C.emit("DmUnread", unreadTotal());
    }

    C.refreshFriends = loadAll;
    C.friendStatus = (userId) => {
      if (state.overview.friends.some((f) => f.userId === userId)) return "friend";
      const request = state.overview.requests.find((r) => r.userId === userId);
      if (request) return request.incoming ? "pending-in" : "pending-out";
      return "none";
    };
    C.friendshipIdFor = (userId) => {
      const row = state.overview.friends.find((f) => f.userId === userId) || state.overview.requests.find((r) => r.userId === userId);
      return row ? row.friendshipId : 0;
    };
    window.addEventListener("ff:friends-changed", loadAll);
    C.on("FriendsChanged", loadAll);
    C.on("PresenceChanged", (change) => {
      const friend = state.overview.friends.find((f) => f.userId === change.userId);
      if (friend) { friend.isOnline = change.isOnline; if (!state.dm && state.tab === "friends") render(); }
    });
    C.on("DirectMessageReceived", (message) => {
      const peerId = C.isMe(message.senderId) ? message.recipientId : message.senderId;
      if (state.dm && state.dm.peerId === peerId && state.dm.draw) {
        state.dm.draw(message);
        if (!C.isMe(message.senderId)) Api.post("/dm/" + encodeURIComponent(peerId) + "/read").catch(() => {});
      } else {
        if (!C.isMe(message.senderId)) UI.toast(T("Dm.NewMessageFrom", message.senderName), "info");
        loadSilently();
      }
    });
    C.on("DirectMessageUpdated", (message) => {
      const peerId = C.isMe(message.senderId) ? message.recipientId : message.senderId;
      if (state.dm && state.dm.peerId === peerId && state.dm.upsert) state.dm.upsert(message);
    });
    C.on("DirectMessagesRead", loadSilently);
    C.on("Reconnected", loadAll);

    loadAll();
    return root;
  };
})();
