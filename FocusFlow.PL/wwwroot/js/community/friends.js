/* Friends, friend requests and private messages. Mounted inside the community side panel and on /friends. */
(function () {
  "use strict";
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
      const edit = UI.el("button", { type: "button", class: "btn btn-ghost btn-sm", text: "Change" });
      edit.addEventListener("click", () => {
        const input = UI.el("input", { class: "input", type: "text", maxlength: "32", value: state.nickname || "" });
        const form = UI.el("form", null, [UI.field("Nickname", input, "3-32 characters: letters, numbers, dots and underscores. Friends can add you with it.")]);
        form.addEventListener("submit", (event) => event.preventDefault());
        UI.modal({
          title: "Your nickname", body: form,
          actions: [{ label: "Cancel", className: "btn-ghost" }, {
            label: "Save", className: "btn-primary",
            onClick: async ({ button }) => {
              UI.setLoading(button, true, "Saving…");
              try { const result = await Api.put("/friends/nickname", { nickname: input.value }); state.nickname = result.nickname; render(); }
              catch (error) { C.fail(error); UI.setLoading(button, false); return false; }
            }
          }]
        });
      });
      const copy = UI.el("button", { type: "button", class: "btn btn-ghost btn-sm", text: "Copy ID" });
      copy.addEventListener("click", () => window.App.copyText(String(C.me().userId), "Your ID is copied."));
      const link = UI.el("button", { type: "button", class: "btn btn-primary btn-sm", text: "Copy friend link" });
      link.addEventListener("click", () => window.App.copyText(window.App.friendLink(), "Friend link copied. One tap and they can add you."));
      return UI.el("div", { class: "cm-nick" }, [
        UI.el("span", { class: "small muted", text: "Your nickname" }),
        UI.el("strong", { text: state.nickname ? "@" + state.nickname : "…" }), edit, copy, link,
        UI.el("div", { class: "cm-myid small muted", title: "Share this ID so people can add you" }, [
          "ID: ", UI.el("code", { text: String(C.me().userId || "") })])]);
    }

    function addForm() {
      const input = UI.el("input", { class: "input", type: "text", placeholder: "Add by nickname or user id", "aria-label": "Nickname or user id", maxlength: "450" });
      const button = UI.el("button", { type: "submit", class: "btn btn-primary btn-sm", text: "Send request" });
      const form = UI.el("form", { class: "cm-add-friend" }, [input, button]);
      form.addEventListener("submit", async (event) => {
        event.preventDefault();
        if (!input.value.trim()) return;
        UI.setLoading(button, true, "…");
        try { await Api.post("/friends/requests", { identifier: input.value }); input.value = ""; UI.toast("Friend request sent.", "success"); await loadAll(); }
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
      if (!state.overview.friends.length) box.appendChild(UI.el("p", { class: "small muted cm-pad", text: "No friends yet. Add someone by nickname or user id." }));
      state.overview.friends.forEach((friend) => box.appendChild(person(friend, [
        btn("Message", "btn-primary", () => openDm(friend.userId, friend.name)),
        btn("Remove", "btn-ghost", async () => {
          if (await UI.confirmDialog({ title: "Remove friend?", message: friend.name + " will be removed from your friends.", confirmLabel: "Remove" })) run(Api.del("/friends/" + friend.friendshipId));
        })])));
      return box;
    }
    function requestsTab() {
      const box = UI.el("div");
      if (!state.overview.requests.length) box.appendChild(UI.el("p", { class: "small muted cm-pad", text: "No pending requests." }));
      state.overview.requests.forEach((request) => box.appendChild(person(request, request.incoming
        ? [btn("Accept", "btn-primary", () => run(Api.post("/friends/" + request.friendshipId + "/accept"))), btn("Decline", "btn-ghost", () => run(Api.post("/friends/" + request.friendshipId + "/decline")))]
        : [UI.el("span", { class: "small muted", text: "Sent" }), btn("Cancel", "btn-ghost", () => run(Api.del("/friends/" + request.friendshipId)))])));
      return box;
    }
    function messagesTab() {
      const box = UI.el("div");
      if (!state.conversations.length) box.appendChild(UI.el("p", { class: "small muted cm-pad", text: "No conversations yet. Message a friend or a teammate." }));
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
      const input = UI.el("textarea", { class: "cm-input", rows: "1", maxlength: "2000", placeholder: "Message " + dm.name, "aria-label": "Private message" });
      const send = UI.el("button", { type: "button", class: "btn btn-primary cm-send", text: "Send" });
      const back = UI.el("button", { type: "button", class: "btn btn-ghost btn-sm", text: "← Back" });
      back.addEventListener("click", () => { state.dm = null; state.tab = "messages"; loadAll(); });
      const composer = UI.el("div", { class: "cm-composer" }, [input, send]);
      const attach = window.ChatAttachments ? ChatAttachments.mount(composer, input) : null;
      dm.list = list;
      const draw = (m) => {
        if (list.querySelector('[data-id="' + m.directMessageId + '"]')) return;
        const mine = C.isMe(m.senderId);
        const attachment = window.ChatAttachments ? ChatAttachments.render(m) : null;
        list.appendChild(UI.el("div", { class: "cm-dm-msg" + (mine ? " mine" : ""), dataset: { id: String(m.directMessageId) } }, [
          UI.el("div", { class: "cm-bubble" }, [m.content ? C.richText(m.content) : null, attachment]),
          UI.el("div", { class: "cm-time", text: UI.formatTime(m.sentAt) + (mine && m.readAt ? " · Seen" : "") })]));
        list.scrollTop = list.scrollHeight;
      };
      dm.draw = draw;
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
          const message = await Api.post("/dm/" + encodeURIComponent(dm.peerId) + "/messages", body);
          input.value = "";
          if (attach) attach.clear();
          draw(message);
        }
        catch (error) { C.fail(error); } finally { send.disabled = false; input.focus(); }
      }
      send.addEventListener("click", submit);
      input.addEventListener("keydown", (event) => { if (event.key === "Enter" && !event.shiftKey) { event.preventDefault(); submit(); } });
      Api.get("/dm/" + encodeURIComponent(dm.peerId) + "/messages?limit=50").then((page) => {
        page.forEach(draw);
        if (!page.length) list.appendChild(UI.el("p", { class: "small muted cm-pad", text: "Say hello to " + dm.name + "." }));
        Api.post("/dm/" + encodeURIComponent(dm.peerId) + "/read").then(loadSilently).catch(() => {});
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
        ["friends", "Friends (" + state.overview.friends.length + ")"],
        ["requests", "Requests" + (state.overview.requests.filter((r) => r.incoming).length ? " (" + state.overview.requests.filter((r) => r.incoming).length + ")" : "")],
        ["messages", "Messages" + (unreadTotal() ? " (" + unreadTotal() + ")" : "")]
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
        if (!C.isMe(message.senderId)) UI.toast("New message from " + message.senderName, "info");
        loadSilently();
      }
    });
    C.on("DirectMessagesRead", loadSilently);
    C.on("Reconnected", loadAll);

    loadAll();
    return root;
  };
})();
