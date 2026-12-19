/* Profile card page (/u/{id}): the Discord-style card one user sees for another.
   Everything rendered here comes from GET /api/profile/{userId}, so the card never
   shows a field the API did not return. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }

  const root = document.getElementById("pf-root");
  if (!root) return;

  const userId = root.dataset.userId || "";
  const loading = document.getElementById("pf-loading");
  const errorBox = document.getElementById("pf-error");
  const card = document.getElementById("pf-card");
  const banner = document.getElementById("pf-banner");
  const avatarBox = document.getElementById("pf-avatar");
  const nameEl = document.getElementById("pf-name");
  const usernameEl = document.getElementById("pf-username");
  const badgesEl = document.getElementById("pf-badges");
  const actionsEl = document.getElementById("pf-actions");
  const bioEl = document.getElementById("pf-bio");
  const memberSinceEl = document.getElementById("pf-member-since");
  const connectionsBlock = document.getElementById("pf-connections-block");
  const connectionsEl = document.getElementById("pf-connections");
  const noteBlock = document.getElementById("pf-note-block");
  const noteEl = document.getElementById("pf-note");

  const NOTE_MAX = 280;
  const PROVIDER_NAMES = { google: "Google", linkedin: "LinkedIn" };

  /* Static icon paths. No user data is ever placed in these strings. */
  const ICONS = {
    message: '<path d="M21 11.5a8.4 8.4 0 0 1-9 8.4 9.6 9.6 0 0 1-2.8-.4L4 21l1.6-4.3A8.2 8.2 0 0 1 3 11.5 8.4 8.4 0 0 1 12 3a8.4 8.4 0 0 1 9 8.5z"/>',
    pencil: '<path d="M4 20h4L20 8l-4-4L4 16v4z"/><path d="M14 6l4 4"/>',
    check: '<path d="M20 6L9 17l-5-5"/>',
    shield: '<path d="M12 3l7 3v5c0 4.4-3 8.2-7 9.8C8 19.2 5 15.4 5 11V6l7-3z"/>',
    plus: '<path d="M12 5v14M5 12h14"/>',
    more: '<path d="M5 12h.01M12 12h.01M19 12h.01"/>'
  };

  function icon(name) {
    const span = document.createElement("span");
    span.className = "pf-icon";
    span.setAttribute("aria-hidden", "true");
    span.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" ' +
      'stroke-linecap="round" stroke-linejoin="round">' + (ICONS[name] || "") + "</svg>";
    return span;
  }

  let profile = null;

  function locale() {
    return document.documentElement.lang || undefined;
  }

  /** Stable hue per user, so someone without a cover still gets a recognisable banner. */
  function hueFor(value) {
    let hash = 0;
    for (let i = 0; i < value.length; i += 1) {
      hash = (hash * 31 + value.charCodeAt(i)) % 360;
    }
    return hash;
  }

  function paintBanner() {
    const hue = hueFor(profile.userId || "focusflow");
    banner.style.backgroundImage =
      "linear-gradient(135deg, hsl(" + hue + " 58% 46%), hsl(" + ((hue + 46) % 360) + " 54% 32%))";
    if (!profile.coverUrl) return;
    const path = profile.coverUrl.startsWith("/api") ? profile.coverUrl.slice(4) : profile.coverUrl;
    Api.fetchBlob(path)
      .then((blob) => {
        const url = URL.createObjectURL(blob);
        banner.style.backgroundImage = "url(\"" + url + "\")";
        banner.style.backgroundSize = "cover";
        banner.style.backgroundPosition = "center";
      })
      .catch(() => { /* keep the generated banner */ });
  }

  function paintAvatar() {
    UI.clear(avatarBox);
    avatarBox.appendChild(UI.avatarElement({
      userId: profile.userId,
      name: profile.fullName,
      avatarUrl: profile.avatarUrl
    }, ""));
    const presence = UI.el("span", {
      class: "pf-presence" + (profile.isOnline ? " on" : ""),
      title: profile.isOnline ? T("PublicProfile.Online") : T("PublicProfile.Offline")
    });
    avatarBox.appendChild(presence);
  }

  function paintBadges() {
    UI.clear(badgesEl);
    if (profile.role === "Admin") {
      badgesEl.appendChild(UI.el("span", { class: "pf-badge pf-badge-gold", title: T("PublicProfile.AdminHint") },
        [icon("shield"), T("PublicProfile.BadgeAdmin")]));
    }
    if (profile.isVerified) {
      badgesEl.appendChild(UI.el("span", { class: "pf-badge pf-badge-green", title: T("PublicProfile.VerifiedHint") },
        [icon("check"), T("PublicProfile.BadgeVerified")]));
    }
  }

  function profileLink() {
    return location.origin + "/u/" + encodeURIComponent(profile.userId);
  }

  function copyLink() {
    window.App.copyText(profileLink(), T("PublicProfile.LinkCopied"));
  }

  function messageButton(primary) {
    const button = UI.el("button", {
      type: "button",
      class: "btn" + (primary ? " pf-action-main" : "")
    }, [icon("message"), T("PublicProfile.Message")]);
    button.addEventListener("click", () => {
      location.href = "/friends?dm=" + encodeURIComponent(profile.userId) + "&name=" + encodeURIComponent(profile.fullName);
    });
    return button;
  }

  function moreButton(items) {
    const button = UI.el("button", {
      type: "button",
      class: "btn pf-icon-btn",
      title: T("PublicProfile.MoreActions"),
      "aria-label": T("PublicProfile.MoreActions")
    }, [icon("more")]);
    button.addEventListener("click", () => {
      const body = UI.el("div", { class: "stack" });
      items.forEach((item) => {
        const row = UI.el("button", { type: "button", class: "btn " + (item.danger ? "btn-danger" : ""), text: item.label });
        row.style.width = "100%";
        row.style.justifyContent = "flex-start";
        row.addEventListener("click", async () => {
          dialog.close();
          await item.onClick();
        });
        body.appendChild(row);
      });
      const dialog = UI.modal({ title: profile.fullName, body });
    });
    return button;
  }

  async function refresh() {
    await load();
  }

  function buildActions() {
    UI.clear(actionsEl);
    const relationship = profile.relationship;

    if (relationship === "self") {
      const edit = UI.el("a", { class: "btn pf-action-main", href: "/profile" },
        [icon("pencil"), T("PublicProfile.EditProfile")]);
      actionsEl.appendChild(edit);
      actionsEl.appendChild(moreButton([
        { label: T("PublicProfile.CopyLink"), onClick: async () => copyLink() }
      ]));
      return;
    }

    if (relationship === "friends") {
      actionsEl.appendChild(messageButton(true));
      actionsEl.appendChild(moreButton([
        { label: T("PublicProfile.CopyLink"), onClick: async () => copyLink() },
        {
          label: T("PublicProfile.RemoveFriend"),
          danger: true,
          onClick: async () => {
            if (!profile.friendshipId) return;
            await Api.del("/friends/" + profile.friendshipId);
            UI.toast(T("PublicProfile.FriendRemoved"), "success");
            await refresh();
          }
        }
      ]));
      return;
    }

    if (relationship === "incoming") {
      const accept = UI.el("button", { type: "button", class: "btn pf-action-main" },
        [icon("check"), T("PublicProfile.Accept")]);
      accept.addEventListener("click", async () => {
        UI.setLoading(accept, true);
        try {
          await Api.post("/friends/" + profile.friendshipId + "/accept");
          UI.toast(T("PublicProfile.FriendAdded", profile.fullName), "success");
          await refresh();
        } catch (error) {
          UI.toast(error.message, "error");
          UI.setLoading(accept, false);
        }
      });
      const decline = UI.el("button", { type: "button", class: "btn", text: T("PublicProfile.Decline") });
      decline.addEventListener("click", async () => {
        UI.setLoading(decline, true);
        try {
          await Api.post("/friends/" + profile.friendshipId + "/decline");
          await refresh();
        } catch (error) {
          UI.toast(error.message, "error");
          UI.setLoading(decline, false);
        }
      });
      actionsEl.appendChild(accept);
      actionsEl.appendChild(decline);
      actionsEl.appendChild(moreButton([
        { label: T("PublicProfile.CopyLink"), onClick: async () => copyLink() }
      ]));
      return;
    }

    if (relationship === "requested") {
      const pending = UI.el("button", { type: "button", class: "btn pf-action-main", text: T("PublicProfile.Requested"), disabled: true });
      actionsEl.appendChild(pending);
      actionsEl.appendChild(moreButton([
        {
          label: T("PublicProfile.CancelRequest"),
          onClick: async () => {
            if (!profile.friendshipId) return;
            await Api.del("/friends/" + profile.friendshipId);
            await refresh();
          }
        },
        { label: T("PublicProfile.CopyLink"), onClick: async () => copyLink() }
      ]));
      return;
    }

    const add = UI.el("button", { type: "button", class: "btn pf-action-main" },
      [icon("plus"), T("PublicProfile.AddFriend")]);
    add.addEventListener("click", async () => {
      UI.setLoading(add, true);
      try {
        await Api.post("/friends/requests", { identifier: profile.userId });
        UI.toast(T("PublicProfile.RequestSentTo", profile.fullName), "success");
        await refresh();
      } catch (error) {
        UI.toast(error.message, "error");
        UI.setLoading(add, false);
      }
    });
    actionsEl.appendChild(add);
    actionsEl.appendChild(moreButton([
      { label: T("PublicProfile.CopyLink"), onClick: async () => copyLink() }
    ]));
  }

  function paintConnections() {
    UI.clear(connectionsEl);
    const connections = profile.connections || [];
    connectionsBlock.hidden = connections.length === 0;
    connections.forEach((provider) => {
      const key = String(provider || "").toLowerCase();
      const label = PROVIDER_NAMES[key] || provider;
      connectionsEl.appendChild(UI.el("div", { class: "pf-connection" }, [
        UI.el("span", { class: "pf-connection-icon", "aria-hidden": "true", text: String(label || "?").charAt(0).toUpperCase() }),
        UI.el("span", { class: "pf-connection-name", text: label }),
        UI.el("span", { class: "pf-connection-state", text: T("PublicProfile.Linked") })
      ]));
    });
  }

  function paintNote() {
    if (profile.relationship === "self") {
      noteBlock.hidden = true;
      return;
    }

    noteBlock.hidden = false;
    UI.clear(noteEl);

    if (profile.note) {
      const text = UI.el("p", { class: "pf-note-text", text: profile.note });
      const edit = UI.el("button", { type: "button", class: "btn btn-sm" },
        [icon("pencil"), T("PublicProfile.EditNote")]);
      edit.addEventListener("click", openNoteForm);
      noteEl.appendChild(text);
      noteEl.appendChild(UI.el("div", { class: "row mt-2" }, [edit]));
      return;
    }

    const add = UI.el("button", { type: "button", class: "pf-note-add" },
      [icon("plus"), T("PublicProfile.AddNote")]);
    add.addEventListener("click", openNoteForm);
    noteEl.appendChild(add);
  }

  function openNoteForm() {
    UI.clear(noteEl);
    const textarea = UI.el("textarea", {
      class: "input",
      maxlength: String(NOTE_MAX),
      rows: "3",
      placeholder: T("PublicProfile.NotePlaceholder"),
      "aria-label": T("PublicProfile.Note")
    });
    textarea.value = profile.note || "";

    const count = UI.el("span", { class: "pf-note-count", text: (textarea.value.length) + "/" + NOTE_MAX });
    textarea.addEventListener("input", () => { count.textContent = textarea.value.length + "/" + NOTE_MAX; });

    const save = UI.el("button", { type: "button", class: "btn btn-primary btn-sm", text: T("PublicProfile.SaveNote") });
    const cancel = UI.el("button", { type: "button", class: "btn btn-sm", text: T("Common.Cancel") });
    cancel.addEventListener("click", paintNote);
    save.addEventListener("click", async () => {
      UI.setLoading(save, true);
      try {
        const result = await Api.put("/profile/" + encodeURIComponent(profile.userId) + "/note", { body: textarea.value });
        profile.note = result ? result.note : null;
        UI.toast(T("PublicProfile.NoteSaved"), "success");
        paintNote();
      } catch (error) {
        UI.toast(error.message, "error");
        UI.setLoading(save, false);
      }
    });

    noteEl.appendChild(UI.el("div", { class: "pf-note-form" }, [
      textarea,
      UI.el("div", { class: "pf-note-form-actions" }, [save, cancel, count])
    ]));
    textarea.focus();
  }

  function paint() {
    document.title = profile.fullName + " — Focus Flow";
    paintBanner();
    paintAvatar();
    nameEl.textContent = profile.fullName;
    usernameEl.textContent = profile.nickname ? "@" + profile.nickname : "";
    paintBadges();
    buildActions();

    UI.clear(bioEl);
    bioEl.classList.toggle("pf-empty", !profile.bio);
    if (profile.bio) {
      bioEl.textContent = profile.bio;
    } else if (profile.relationship === "self") {
      const addBio = UI.el("a", { class: "pf-note-add", href: "/profile" },
        [icon("pencil"), T("PublicProfile.AddBio")]);
      bioEl.appendChild(addBio);
    } else {
      bioEl.textContent = T("PublicProfile.NoBio");
    }

    const since = new Date(profile.memberSince);
    memberSinceEl.textContent = Number.isNaN(since.getTime())
      ? ""
      : since.toLocaleDateString(locale(), { month: "short", day: "numeric", year: "numeric" });

    paintConnections();
    paintNote();
    card.hidden = false;
  }

  async function load() {
    loading.hidden = false;
    errorBox.hidden = true;
    card.hidden = true;
    try {
      profile = await Api.get("/profile/" + encodeURIComponent(userId));
      loading.hidden = true;
      paint();
    } catch (error) {
      loading.hidden = true;
      errorBox.hidden = false;
      UI.clear(errorBox);
      const message = error.status === 404 ? T("PublicProfile.NotAvailable") : error.message;
      errorBox.appendChild(UI.errorBlock(message, () => load()));
    }
  }

  if (!userId) {
    loading.hidden = true;
    errorBox.hidden = false;
    errorBox.appendChild(UI.errorBlock(T("PublicProfile.NotAvailable"), null));
    return;
  }

  load();
})();
