/* Right panel: team members split into online/offline, with owner moderation actions. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }
  const C = window.Community;
  const expanded = new Set();

  const isMuted = (member) => member.mutedUntil && new Date(member.mutedUntil) > new Date();

  async function action(promise, ok) {
    try { await promise; if (ok) UI.toast(ok, "success"); } catch (error) { C.fail(error); }
  }

  function friendControl(member) {
    const status = C.friendStatus ? C.friendStatus(member.userId) : "none";
    if (status === "friend") return UI.el("span", { class: "ws-friend-tag", title: T("Members.YouAreFriends"), text: T("Members.Friend") });
    if (status === "pending-out") return UI.el("span", { class: "ws-friend-tag pending", title: T("Members.RequestSent"), text: T("Members.Pending") });
    if (status === "pending-in") {
      const accept = UI.el("button", { type: "button", class: "ws-mini-btn primary", title: T("Members.TheyAsked"), text: T("Friends.Accept") });
      accept.addEventListener("click", async (event) => {
        event.stopPropagation();
        await action(Api.post("/friends/" + C.friendshipIdFor(member.userId) + "/accept"), T("Members.NowFriends"));
        if (C.refreshFriends) C.refreshFriends();
      });
      return accept;
    }
    const add = UI.el("button", { type: "button", class: "ws-mini-btn", title: "Send " + member.name + " a friend request", "aria-label": "Add " + member.name + " as a friend", text: T("Members.Add") });
    add.addEventListener("click", async (event) => {
      event.stopPropagation();
      add.disabled = true;
      await action(window.App.sendFriendRequest(member.userId), T("Members.RequestSentTo", member.name));
      if (C.refreshFriends) C.refreshFriends();
    });
    return add;
  }

  function memberRow(member) {
    const you = C.isMe(member.userId);
    const open = expanded.has(member.userId) && !you;
    const message = you ? null : UI.el("button", { type: "button", class: "ws-icon-action", title: "Message " + member.name, "aria-label": "Message " + member.name, text: "💬" });
    if (message) message.addEventListener("click", (event) => { event.stopPropagation(); C.openDm(member.userId, member.name); });
    const row = UI.el("div", { class: "cm-member" + (member.isOnline ? " online" : "") + (open ? " open" : "") }, [
      UI.el("div", { class: "cm-member-main", role: "button", tabindex: "0" }, [
        UI.el("span", { class: "cm-avatar-wrap" }, [
          UI.avatarElement({ userId: member.userId, name: member.name, avatarUrl: member.avatarUrl }, "avatar-sm"),
          UI.el("span", { class: "cm-status-dot" + (member.isOnline ? " on" : ""), title: member.isOnline ? T("Members.Online") : T("Members.Offline") })
        ]),
        UI.el("div", { class: "cm-member-text" }, [
          UI.el("div", { class: "cm-member-name" }, [
            UI.el("span", { class: "cm-member-label", text: member.name + (you ? " (you)" : "") }),
            member.role === "Owner" ? UI.el("span", { class: "badge badge-primary", text: T("Members.Owner") }) : null,
            member.voiceChannelId ? UI.el("span", { title: T("Members.InVoice"), text: "🎙" }) : null,
            isMuted(member) ? UI.el("span", { title: T("Members.MutedBy"), text: "🔇" }) : null
          ]),
          member.nickname ? UI.el("div", { class: "cm-member-nick small muted", text: "@" + member.nickname }) : null
        ]),
        you ? null : UI.el("div", { class: "ws-member-quick" }, [message, friendControl(member)])
      ])
    ]);
    const toggle = () => {
      if (you) return;
      if (expanded.has(member.userId)) expanded.delete(member.userId); else expanded.add(member.userId);
      C.renderMembers();
    };
    const main = row.querySelector(".cm-member-main");
    main.addEventListener("click", toggle);
    main.addEventListener("keydown", (event) => { if (event.key === "Enter" || event.key === " ") { event.preventDefault(); toggle(); } });
    if (open) {
      const copy = (text, ok) => window.App.copyText(text, ok);
      const details = UI.el("div", { class: "ws-member-details" }, [
        UI.el("div", { class: "ws-member-id" }, [
          UI.el("span", { class: "small muted", text: T("Members.UserId") }),
          UI.el("code", { text: member.userId, title: member.userId })
        ]),
        UI.el("div", { class: "cm-member-actions" }, (() => {
          const buttons = [];
          const copyId = UI.el("button", { type: "button", class: "btn btn-sm", text: T("Members.CopyId") });
          copyId.addEventListener("click", () => copy(member.userId, T("Members.IdCopied")));
          const copyLink = UI.el("button", { type: "button", class: "btn btn-sm", text: T("Members.CopyLink") });
          copyLink.addEventListener("click", () => copy(window.App.friendLink(member.userId), T("Members.LinkCopied")));
          const viewProfile = UI.el("button", { type: "button", class: "btn btn-sm btn-primary", text: T("Members.ViewProfile") });
          viewProfile.addEventListener("click", () => { location.href = "/u/" + encodeURIComponent(member.userId); });
          buttons.push(viewProfile, copyId, copyLink);
          if (C.state.isOwner && member.role !== "Owner") {
            if (isMuted(member)) {
              const unmute = UI.el("button", { type: "button", class: "btn btn-sm", text: T("Members.Unmute") });
              unmute.addEventListener("click", () => action(Api.post(C.teamPath("/members/" + encodeURIComponent(member.userId) + "/unmute")), T("Members.Unmuted")));
              buttons.push(unmute);
            } else {
              const mute = UI.el("button", { type: "button", class: "btn btn-sm btn-ghost", text: T("Members.Mute10") });
              mute.addEventListener("click", () => action(Api.post(C.teamPath("/members/" + encodeURIComponent(member.userId) + "/mute"), { minutes: 10 }), T("Members.Muted10")));
              buttons.push(mute);
            }
          }
          return buttons;
        })())
      ]);
      row.appendChild(details);
    }
    return row;
  }

  C.renderMembers = function () {
    const host = document.getElementById("cm-members");
    if (!host) return;
    UI.clear(host);
    const online = C.state.members.filter((m) => m.isOnline);
    const offline = C.state.members.filter((m) => !m.isOnline);
    host.appendChild(UI.el("div", { class: "cm-section-title", text: "Online — " + online.length }));
    online.forEach((member) => host.appendChild(memberRow(member)));
    host.appendChild(UI.el("div", { class: "cm-section-title", text: "Offline — " + offline.length }));
    offline.forEach((member) => host.appendChild(memberRow(member)));
    const badge = document.getElementById("cm-online-count");
    if (badge) badge.textContent = String(online.length);
    C.emit("MembersRendered");
  };

  C.loadMembers = async function () {
    try {
      C.state.members = await Api.get(C.teamPath("/members/presence"));
      C.renderMembers();
    } catch (error) { C.fail(error); }
  };

  C.on("PresenceChanged", (change) => {
    const member = C.state.members.find((m) => m.userId === change.userId);
    if (!member) return;
    member.isOnline = change.isOnline;
    C.state.members.sort((a, b) => Number(b.isOnline) - Number(a.isOnline) || a.name.localeCompare(b.name));
    C.renderMembers();
  });
  C.on("MemberMuteChanged", ({ teamId, userId, mutedUntil }) => {
    if (teamId !== C.state.teamId) return;
    const member = C.state.members.find((m) => m.userId === userId);
    if (member) { member.mutedUntil = mutedUntil; C.renderMembers(); }
    if (C.isMe(userId) && mutedUntil) UI.toast(T("Members.YouWereMuted"), "error");
  });
  C.on("VoiceStateChanged", () => {
    C.state.members.forEach((member) => {
      member.voiceChannelId = null;
      Object.entries(C.state.voice).forEach(([channelId, people]) => {
        if (people.some((p) => p.userId === member.userId)) member.voiceChannelId = Number(channelId);
      });
    });
    C.renderMembers();
  });
  C.on("FriendsLoaded", () => { if (C.state.members && C.state.members.length) C.renderMembers(); });
})();
