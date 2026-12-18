/* Community core: shared state, a tiny event bus and helpers. Loaded before every other community script. */
(function () {
  "use strict";

  const C = (window.Community = {
    state: {
      teamId: Number(UI.getParam("teamId")) || null,
      isOwner: false,
      layout: null,
      members: [],
      voice: {},
      unread: {},
      typing: new Map(),
      channelId: null,
      config: { iceServers: [{ urls: ["stun:stun.l.google.com:19302"] }], maxMessageLength: 2000 }
    }
  });

  const handlers = {};
  C.on = (event, fn) => { (handlers[event] = handlers[event] || []).push(fn); };
  C.emit = (event, data) => (handlers[event] || []).forEach((fn) => {
    try { fn(data); } catch (error) { console.error("Community handler failed:", event, error); }
  });

  C.me = () => Api.getUser() || {};
  C.isMe = (userId) => String(C.me().userId) === String(userId);
  C.teamPath = (path) => "/teams/" + C.state.teamId + (path || "");
  C.channelPath = (channelId, path) => C.teamPath("/channels/" + channelId + (path || ""));
  C.fail = (error) => UI.toast(error && error.message ? error.message : "Something went wrong.", "error");

  C.allChannels = () => {
    const layout = C.state.layout;
    if (!layout) return [];
    return layout.categories.flatMap((category) => category.channels).concat(layout.uncategorized);
  };
  C.channel = (id) => C.allChannels().find((channel) => channel.channelId === Number(id)) || null;

  C.EMOJIS = ["👍", "❤️", "😂", "🎉", "🔥", "👏", "😮", "😢", "🙏", "💯", "✅", "👀", "🤔", "😍", "🚀", "☕", "📚", "💡", "😎", "🥳", "👌", "💪", "🙌", "😅"];

  /** Renders message text with @mentions and http(s) links, always through text nodes. */
  C.richText = function (text) {
    const root = document.createElement("span");
    const pattern = /(@[A-Za-z0-9_.]{3,32}|https?:\/\/[^\s<>"']+)/g;
    let last = 0;
    let match;
    while ((match = pattern.exec(text)) !== null) {
      if (match.index > last) root.appendChild(document.createTextNode(text.slice(last, match.index)));
      const value = match[0];
      if (value.startsWith("@")) {
        root.appendChild(UI.el("span", { class: "cm-mention", text: value }));
      } else {
        root.appendChild(UI.el("a", { href: value, target: "_blank", rel: "noopener noreferrer", text: value }));
      }
      last = match.index + value.length;
    }
    if (last < text.length) root.appendChild(document.createTextNode(text.slice(last)));
    return root;
  };

  /** Small popover that lets the user pick an emoji. */
  C.pickEmoji = function (anchor, onPick) {
    document.querySelectorAll(".cm-emoji-picker").forEach((node) => node.remove());
    const picker = UI.el("div", { class: "cm-emoji-picker", role: "dialog", "aria-label": "Choose an emoji" });
    C.EMOJIS.forEach((emoji) => {
      const button = UI.el("button", { type: "button", class: "cm-emoji-option", text: emoji });
      button.addEventListener("click", () => { picker.remove(); onPick(emoji); });
      picker.appendChild(button);
    });
    document.body.appendChild(picker);
    const box = anchor.getBoundingClientRect();
    picker.style.top = Math.min(window.innerHeight - picker.offsetHeight - 8, box.bottom + 6) + "px";
    picker.style.left = Math.max(8, Math.min(window.innerWidth - picker.offsetWidth - 8, box.left)) + "px";
    setTimeout(() => {
      const close = (event) => {
        if (picker.contains(event.target)) return;
        picker.remove();
        document.removeEventListener("click", close, true);
      };
      document.addEventListener("click", close, true);
    }, 0);
  };

  C.reportMessage = function (targetType, targetId) {
    const reason = UI.el("select", { class: "select" }, [
      "Spam", "Harassment", "HateSpeech", "InappropriateContent", "Impersonation", "Cheating", "Other"
    ].map((value) => UI.el("option", { value, text: value === "HateSpeech" ? "Hate speech"
      : value === "InappropriateContent" ? "Inappropriate content" : value })));
    const details = UI.el("textarea", { class: "input", rows: "3", maxlength: "2000", placeholder: "What happened? (optional)" });
    const form = UI.el("form", null, [UI.field("Reason", reason), UI.field("Details", details)]);
    form.addEventListener("submit", (event) => event.preventDefault());
    UI.modal({
      title: "Report message",
      body: form,
      actions: [{ label: "Cancel", className: "btn-ghost" }, {
        label: "Submit report", className: "btn-danger",
        onClick: async ({ button }) => {
          UI.setLoading(button, true, "…");
          try {
            await Api.post("/moderation/reports", {
              targetType, targetId, reason: reason.value, details: details.value || null
            });
            UI.toast("Report submitted. Thank you.", "success");
          } catch (error) { C.fail(error); UI.setLoading(button, false); return false; }
        }
      }]
    });
  };

  C.formatWhen = (value) => {
    const date = new Date(value);
    const today = new Date();
    return date.toDateString() === today.toDateString() ? UI.formatTime(value) : UI.formatDate(value) + " " + UI.formatTime(value);
  };
})();
