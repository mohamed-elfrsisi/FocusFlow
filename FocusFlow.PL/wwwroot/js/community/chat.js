/* Message pane: used for a channel timeline and for a thread. Handles sending, reactions, edit/delete and typing. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }
  const C = window.Community;
  const panes = new Set();
  const PAGE = 50;

  C.createPane = function (options) {
    const pane = { channelId: options.channelId, threadId: options.threadId || null, messages: new Map(), root: null };
    const list = UI.el("div", { class: "cm-messages", "aria-live": "polite" });
    const older = UI.el("button", { type: "button", class: "btn btn-ghost btn-sm cm-load-older", text: T("Chat.LoadOlder"), hidden: true });
    const typingEl = UI.el("div", { class: "cm-typing" });
    const input = UI.el("textarea", {
      class: "cm-input", rows: "1", maxlength: String(C.state.config.maxMessageLength),
      placeholder: options.placeholder || T("Chat.Placeholder"), "aria-label": T("Chat.Message")
    });
    const emojiButton = UI.el("button", { type: "button", class: "btn btn-ghost cm-composer-btn", "aria-label": T("Chat.Emoji"), text: "😊" });
    const sendButton = UI.el("button", { type: "button", class: "btn btn-primary cm-send", text: T("Chat.Send") });
    const composer = UI.el("div", { class: "cm-composer" }, [emojiButton, input, sendButton]);
    const attach = window.ChatAttachments ? ChatAttachments.mount(composer, input) : null;
    pane.root = UI.el("div", { class: "cm-pane" }, [list, typingEl, composer]);
    list.prepend(older);

    const nearBottom = () => list.scrollHeight - list.scrollTop - list.clientHeight < 120;
    const scrollDown = () => { list.scrollTop = list.scrollHeight; };
    const key = () => pane.channelId + ":" + (pane.threadId || 0);

    function reactionRow(message) {
      const row = UI.el("div", { class: "cm-reactions" });
      message.reactions.forEach((reaction) => {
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
      try { await Api.post(C.channelPath(message.channelId, "/messages/" + message.messageId + "/reactions"), { emoji }); }
      catch (error) { C.fail(error); }
    }

    /** Everything the ⋯ menu offers on a channel message. */
    function menuItems(message, ctx) {
      const mine = C.isMe(message.senderId);
      const text = (message.content || "").trim() || message.attachmentName || "";
      return [
        { icon: "😊", label: T("Chat.AddReaction"), onSelect: () => C.pickEmoji(ctx.row || ctx.trigger, (emoji) => toggleReaction(message, emoji)) },
        { icon: "💬", label: T("Chat.ReplyInThreadShort"), hidden: !(!pane.threadId && options.onOpenThread), onSelect: () => options.onOpenThread(message) },
        { icon: "⧉", label: T("Chat.CopyText"), hidden: !text, onSelect: () => window.App.copyText(text, T("Chat.MessageCopied")) },
        { separator: true },
        { icon: "✎", label: T("Chat.EditMessage"), hidden: !mine, onSelect: () => beginEdit(message) },
        { icon: "🗑", label: T("Chat.DeleteMessage"), danger: true, hidden: !(mine || C.state.isOwner), onSelect: () => removeMessage(message) },
        { separator: true, hidden: mine },
        { icon: "🚩", label: T("Report.Title"), hidden: mine, onSelect: () => C.reportMessage("ChannelMessage", message.messageId) }
      ];
    }

    async function removeMessage(message) {
      const ok = await UI.confirmDialog({ title: T("Chat.DeleteTitle"), message: T("Chat.DeleteConfirm"), confirmLabel: T("Common.Delete") });
      if (!ok) return;
      try { await Api.del(C.channelPath(message.channelId, "/messages/" + message.messageId)); }
      catch (error) { C.fail(error); }
    }

    function beginEdit(message) {
      const row = pane.messages.get(message.messageId);
      if (!row) return;
      const body = row.el.querySelector(".cm-body");
      const field = UI.el("textarea", { class: "cm-input cm-edit", rows: "2", maxlength: String(C.state.config.maxMessageLength) });
      field.value = message.content;
      const save = UI.el("button", { type: "button", class: "btn btn-primary btn-sm", text: T("Chat.Save") });
      const cancel = UI.el("button", { type: "button", class: "btn btn-ghost btn-sm", text: T("Common.Cancel") });
      const box = UI.el("div", { class: "cm-edit-box" }, [field, UI.el("div", { class: "cm-edit-actions" }, [save, cancel])]);
      body.replaceWith(box);
      field.focus();
      cancel.addEventListener("click", () => pane.upsert(message));
      const submit = async () => {
        const content = field.value.trim();
        if (!content) return;
        UI.setLoading(save, true, "…");
        try { await Api.patch(C.channelPath(message.channelId, "/messages/" + message.messageId), { content }); }
        catch (error) { C.fail(error); UI.setLoading(save, false); }
      };
      save.addEventListener("click", submit);
      field.addEventListener("keydown", (event) => {
        if (event.key === "Enter" && !event.shiftKey) { event.preventDefault(); submit(); }
        if (event.key === "Escape") pane.upsert(message);
      });
    }

    function renderMessage(message) {
      const header = UI.el("div", { class: "cm-msg-head" }, [
        UI.el("span", { class: "cm-author" + (C.isMe(message.senderId) ? " me" : ""), text: message.senderName }),
        UI.el("span", { class: "cm-time", text: C.formatWhen(message.createdAt) }),
        message.editedAt && !message.isDeleted ? UI.el("span", { class: "cm-edited", text: "(edited)" }) : null
      ]);
      const body = message.isDeleted
        ? UI.el("div", { class: "cm-body cm-deleted", text: T("Chat.Deleted") })
        : UI.el("div", { class: "cm-body" }, C.richText(message.content));
      const attachment = !message.isDeleted && window.ChatAttachments ? ChatAttachments.render(message) : null;
      const children = [header, body];
      if (attachment) children.push(attachment);
      if (!message.isDeleted && message.reactions.length) children.push(reactionRow(message));
      if (!message.isDeleted && !pane.threadId && message.startedThreadId) {
        const count = message.threadReplyCount;
        const open = UI.el("button", { type: "button", class: "cm-thread-link", text: "💬 " + count + (count === 1 ? " reply" : " replies") });
        open.addEventListener("click", () => options.onOpenThread && options.onOpenThread(message));
        children.push(open);
      }
      const main = UI.el("div", { class: "cm-msg-main" }, children);
      const bar = UI.el("div", { class: "cm-actions", role: "toolbar", "aria-label": T("Chat.MessageActions") });
      const el = UI.el("div", { class: "cm-msg", dataset: { id: String(message.messageId) } }, [
        UI.avatarElement({ userId: message.senderId, name: message.senderName, avatarUrl: message.senderAvatarUrl }, "avatar-sm"),
        main,
        message.isDeleted ? null : bar
      ]);
      if (!message.isDeleted) {
        C.msgMenu.attach({
          row: el,
          host: bar,
          onReact: (anchor) => C.pickEmoji(anchor, (emoji) => toggleReaction(message, emoji)),
          items: (ctx) => menuItems(message, ctx)
        });
      }
      return el;
    }

    pane.upsert = (message) => {
      const stick = nearBottom();
      const existing = pane.messages.get(message.messageId);
      const el = renderMessage(message);
      if (existing) {
        existing.el.replaceWith(el);
      } else {
        const next = [...pane.messages.values()].find((row) => row.data.messageId > message.messageId);
        if (next) next.el.before(el); else list.appendChild(el);
      }
      pane.messages.set(message.messageId, { data: message, el });
      if (!existing && stick) scrollDown();
    };
    pane.remove = (messageId) => {
      const row = pane.messages.get(messageId);
      if (row) pane.upsert(Object.assign({}, row.data, { isDeleted: true, reactions: [] }));
    };
    pane.patch = (messageId, changes) => {
      const row = pane.messages.get(messageId);
      if (row) pane.upsert(Object.assign({}, row.data, changes));
    };

    async function load(before) {
      const query = "?limit=" + PAGE + (pane.threadId ? "&threadId=" + pane.threadId : "") + (before ? "&before=" + before : "");
      try {
        const page = await Api.get(C.channelPath(pane.channelId, "/messages" + query));
        const previousHeight = list.scrollHeight;
        page.forEach((message) => pane.upsert(message));
        older.hidden = page.length < PAGE;
        if (before) list.scrollTop = list.scrollHeight - previousHeight; else scrollDown();
        if (!pane.messages.size) {
          list.appendChild(UI.el("p", { class: "cm-empty small muted", text: pane.threadId ? T("Chat.NoReplies") : T("Chat.ChannelStart") }));
        }
      } catch (error) { C.fail(error); }
    }
    older.addEventListener("click", () => {
      const first = Math.min(...pane.messages.keys());
      load(first);
    });

    async function send() {
      const content = input.value.trim();
      const file = attach ? attach.file() : null;
      if (!content && !file) return;
      sendButton.disabled = true;
      try {
        const uploaded = file ? await ChatAttachments.upload(file) : null;
        const body = { content };
        if (uploaded) {
          body.attachmentUrl = uploaded.url;
          body.attachmentName = uploaded.name;
          body.attachmentKind = uploaded.kind;
        }
        const message = await Api.post(C.channelPath(pane.channelId, "/messages" + (pane.threadId ? "?threadId=" + pane.threadId : "")), body);
        input.value = "";
        input.style.height = "";
        if (attach) attach.clear();
        list.querySelectorAll(".cm-empty").forEach((node) => node.remove());
        pane.upsert(message);
        scrollDown();
      } catch (error) { C.fail(error); }
      finally { sendButton.disabled = false; input.focus(); }
    }
    sendButton.addEventListener("click", send);
    emojiButton.addEventListener("click", () => C.pickEmoji(emojiButton, (emoji) => { input.value += emoji; input.focus(); }));
    let lastTyping = 0;
    input.addEventListener("input", () => {
      input.style.height = "auto";
      input.style.height = Math.min(input.scrollHeight, 140) + "px";
      const now = Date.now();
      if (now - lastTyping > 2500 && input.value.trim()) {
        lastTyping = now;
        C.hub.invoke("Typing", C.state.teamId, pane.channelId, pane.threadId).catch(() => {});
      }
    });
    input.addEventListener("keydown", (event) => {
      if (event.key === "Enter" && !event.shiftKey) { event.preventDefault(); send(); }
    });

    const typingTimer = setInterval(() => {
      const now = Date.now();
      const names = [];
      (C.state.typing.get(key()) || new Map()).forEach((entry, userId) => {
        if (now - entry.at < 4000) names.push(entry.name); else C.state.typing.get(key()).delete(userId);
      });
      typingEl.textContent = names.length === 0 ? "" : names.length === 1 ? names[0] + T("Chat.TypingOneSuffix") : names.slice(0, 2).join(", ") + (names.length > 2 ? T("Chat.AndOthers") : "") + T("Chat.TypingManySuffix");
    }, 1000);

    pane.focus = () => input.focus();
    pane.destroy = () => { clearInterval(typingTimer); panes.delete(pane); pane.root.remove(); };
    panes.add(pane);
    load();
    return pane;
  };

  const sameTimeline = (pane, message) => pane.channelId === message.channelId && (pane.threadId || null) === (message.threadId || null);

  C.on("MessageCreated", ({ teamId, message }) => {
    if (teamId !== C.state.teamId) return;
    let shown = false;
    panes.forEach((pane) => { if (sameTimeline(pane, message)) { pane.upsert(message); shown = true; } });
    if (message.threadId) {
      panes.forEach((pane) => {
        if (pane.channelId !== message.channelId || pane.threadId) return;
        const root = [...pane.messages.values()].find((row) => row.data.startedThreadId === message.threadId);
        if (root) pane.patch(root.data.messageId, { threadReplyCount: root.data.threadReplyCount + 1 });
      });
    }
    if (!shown && !C.isMe(message.senderId) && !message.threadId) {
      C.state.unread[message.channelId] = (C.state.unread[message.channelId] || 0) + 1;
      C.emit("Unread");
    }
  });
  C.on("MessageUpdated", ({ teamId, message }) => {
    if (teamId !== C.state.teamId) return;
    panes.forEach((pane) => { if (sameTimeline(pane, message)) pane.upsert(message); });
  });
  C.on("MessageDeleted", ({ teamId, deleted }) => {
    if (teamId !== C.state.teamId) return;
    panes.forEach((pane) => { if (sameTimeline(pane, deleted)) pane.remove(deleted.messageId); });
  });
  C.on("ReactionsChanged", ({ teamId, change }) => {
    if (teamId !== C.state.teamId) return;
    panes.forEach((pane) => { if (sameTimeline(pane, change)) pane.patch(change.messageId, { reactions: change.reactions }); });
  });
  C.on("ThreadChanged", ({ teamId, thread }) => {
    if (teamId !== C.state.teamId) return;
    panes.forEach((pane) => {
      if (pane.channelId === thread.channelId && !pane.threadId) {
        pane.patch(thread.rootMessageId, { startedThreadId: thread.threadId, threadReplyCount: thread.replyCount });
      }
    });
  });
  C.on("Typing", ({ teamId, typing }) => {
    if (teamId !== C.state.teamId || C.isMe(typing.userId)) return;
    const key = typing.channelId + ":" + (typing.threadId || 0);
    if (!C.state.typing.has(key)) C.state.typing.set(key, new Map());
    C.state.typing.get(key).set(typing.userId, { name: typing.userName, at: Date.now() });
  });
})();
