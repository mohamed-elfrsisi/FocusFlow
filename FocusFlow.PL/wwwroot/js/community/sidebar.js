/* Left sidebar: category/channel tree, voice participants, and owner management dialogs. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }
  const C = window.Community;
  const collapsed = new Set();

  function channelForm(existing, categories, defaults) {
    const name = UI.el("input", { class: "input", type: "text", maxlength: "60", value: existing ? existing.name : "", placeholder: "new-channel" });
    const topic = UI.el("input", { class: "input", type: "text", maxlength: "250", value: existing && existing.topic ? existing.topic : "", placeholder: T("Channel.AboutPlaceholder") });
    const options = [UI.el("option", { value: "", text: T("Channel.NoCategory") })].concat(categories.map((category) =>
      UI.el("option", { value: String(category.categoryId), text: category.name, selected: (existing ? existing.categoryId : defaults.categoryId) === category.categoryId })));
    const category = UI.el("select", { class: "select" }, options);
    const form = UI.el("form", null, [UI.field(T("Channel.Name"), name), UI.field(T("Channel.Category"), category), UI.field(T("Channel.Topic"), topic)]);
    form.addEventListener("submit", (event) => event.preventDefault());
    return { form, name, topic, category };
  }

  function createChannel(defaults) {
    const f = channelForm(null, C.state.layout.categories, defaults);
    UI.modal({
      title: T("Channel.CreateTitle"), body: f.form,
      actions: [{ label: T("Common.Cancel"), className: "btn-ghost" }, {
        label: T("Common.Create"), className: "btn-primary",
        onClick: async ({ button }) => {
          if (!f.name.value.trim()) { UI.showFieldError(f.name, T("Channel.EnterName")); return false; }
          UI.setLoading(button, true, T("Channel.Creating"));
          try {
            await Api.post(C.teamPath("/channels"), {
              name: f.name.value, topic: f.topic.value || null,
              categoryId: f.category.value ? Number(f.category.value) : null
            });
          } catch (error) { C.fail(error); UI.setLoading(button, false); return false; }
        }
      }]
    });
  }

  function editChannel(channel) {
    const f = channelForm(channel, C.state.layout.categories, {});
    UI.modal({
      title: T("Channel.EditTitle"), body: f.form,
      actions: [{ label: T("Common.Cancel"), className: "btn-ghost" }, {
        label: T("Common.Save"), className: "btn-primary",
        onClick: async ({ button }) => {
          UI.setLoading(button, true, T("Channel.Saving"));
          try {
            await Api.patch(C.channelPath(channel.channelId), {
              name: f.name.value, topic: f.topic.value, categoryId: f.category.value ? Number(f.category.value) : null,
              clearCategory: f.category.value ? null : true
            });
          } catch (error) { C.fail(error); UI.setLoading(button, false); return false; }
        }
      }]
    });
  }

  async function deleteChannel(channel) {
    const ok = await UI.confirmDialog({ title: T("Channel.DeleteTitle"), message: T("Channel.DeleteConfirm", channel.name), confirmLabel: T("Channel.DeleteAction") });
    if (!ok) return;
    try { await Api.del(C.channelPath(channel.channelId)); } catch (error) { C.fail(error); }
  }

  function categoryDialog(category) {
    const name = UI.el("input", { class: "input", type: "text", maxlength: "60", value: category ? category.name : "" });
    const form = UI.el("form", null, [UI.field(T("Channel.CategoryName"), name)]);
    form.addEventListener("submit", (event) => event.preventDefault());
    UI.modal({
      title: category ? T("Channel.RenameCategory") : T("Channel.CreateCategory"), body: form,
      actions: [{ label: T("Common.Cancel"), className: "btn-ghost" }, {
        label: category ? "Save" : "Create", className: "btn-primary",
        onClick: async ({ button }) => {
          if (!name.value.trim()) { UI.showFieldError(name, T("Channel.EnterName")); return false; }
          UI.setLoading(button, true, "…");
          try {
            if (category) await Api.put(C.teamPath("/channels/categories/" + category.categoryId), { name: name.value });
            else await Api.post(C.teamPath("/channels/categories"), { name: name.value });
          } catch (error) { C.fail(error); UI.setLoading(button, false); return false; }
        }
      }]
    });
  }

  async function deleteCategory(category) {
    const ok = await UI.confirmDialog({ title: T("Channel.DeleteCategoryTitle"), message: T("Channel.DeleteCategoryConfirm", category.name), confirmLabel: T("Channel.DeleteCategory") });
    if (!ok) return;
    try { await Api.del(C.teamPath("/channels/categories/" + category.categoryId)); } catch (error) { C.fail(error); }
  }

  function iconButton(label, text, handler) {
    const button = UI.el("button", { type: "button", class: "cm-icon-btn", title: label, "aria-label": label, text });
    button.addEventListener("click", (event) => { event.stopPropagation(); handler(); });
    return button;
  }

  function voiceParticipants(channel) {
    const people = C.state.voice[channel.channelId] || [];
    if (!people.length) return null;
    return UI.el("ul", { class: "cm-voice-people" }, people.map((person) => UI.el("li", null, [
      UI.el("span", { class: "cm-voice-name", text: person.name + (C.isMe(person.userId) ? " (you)" : "") }),
      person.isSharingScreen ? UI.el("span", { class: "cm-voice-flag", title: T("Channel.SharingScreen"), text: "🖥" }) : null,
      person.isMuted ? UI.el("span", { class: "cm-voice-flag", title: T("Channel.Muted"), text: "🔇" }) : null
    ])));
  }

  function channelRow(channel) {
    const isVoice = channel.type === "Voice";
    const view = C.state.view || {};
    const active = !isVoice && view.type === "channel" && C.state.channelId === channel.channelId;
    const inVoice = isVoice && C.voice && C.voice.channelId === channel.channelId;
    const unread = C.state.unread[channel.channelId] || 0;
    const row = UI.el("div", { class: "ff-side-item cm-channel" + (active ? " active" : "") + (inVoice ? " in-voice" : "") + (unread ? " unread has-unread" : ""), role: "button", tabindex: "0" }, [
      UI.el("span", { class: "ff-side-ico cm-channel-icon", "aria-hidden": "true" }, isVoice ? "🔊" : UI.el("span", { class: "ff-hash", text: "#" })),
      UI.el("span", { class: "ff-side-label cm-channel-name", text: channel.name }),
      unread ? UI.el("span", { class: "ff-side-badge cm-unread", text: unread > 99 ? "99+" : String(unread) }) : null,
      C.state.isOwner ? UI.el("span", { class: "cm-channel-tools" }, [
        iconButton(T("Channel.EditTitle"), "✎", () => editChannel(channel)),
        iconButton(T("Channel.DeleteAction"), "🗑", () => deleteChannel(channel))
      ]) : null
    ]);
    const activate = () => (isVoice ? C.voice.toggle(channel) : C.selectChannel(channel.channelId));
    row.addEventListener("click", activate);
    row.addEventListener("keydown", (event) => { if (event.key === "Enter" || event.key === " ") { event.preventDefault(); activate(); } });
    const wrap = UI.el("div", { class: "cm-channel-wrap" }, [row]);
    if (channel.topic && !isVoice) row.title = channel.topic;
    if (isVoice) { const people = voiceParticipants(channel); if (people) wrap.appendChild(people); }
    return wrap;
  }

  function sectionHead(title, key, tools) {
    const isCollapsed = collapsed.has(key);
    const caret = UI.el("span", { class: "ff-caret" + (isCollapsed ? " closed" : "") }, "▾");
    const toggle = UI.el("button", { type: "button", class: "ff-side-section-head cm-category-toggle", "aria-expanded": String(!isCollapsed) }, [caret, UI.el("span", { text: title })]);
    toggle.addEventListener("click", () => {
      if (collapsed.has(key)) collapsed.delete(key); else collapsed.add(key);
      C.renderSidebar();
    });
    return UI.el("div", { class: "cm-category-head ws-section-head" }, [toggle, tools || null]);
  }

  /** Slack-style sections: each category is a collapsible section of channels. */
  C.renderSidebar = function () {
    const host = document.getElementById("cm-channels");
    const layout = C.state.layout;
    if (!host || !layout) return;
    UI.clear(host);
    layout.categories.forEach((category) => {
      const key = "c" + category.categoryId;
      const tools = C.state.isOwner ? UI.el("span", { class: "cm-category-tools" }, [
          iconButton(T("Channel.AddChannel"), "+", () => createChannel({ categoryId: category.categoryId })),

        iconButton(T("Channel.RenameSection"), "✎", () => categoryDialog(category)),
        iconButton(T("Channel.DeleteSection"), "🗑", () => deleteCategory(category))
      ]) : null;
      const section = UI.el("section", { class: "ff-side-section" }, [sectionHead(category.name, key, tools)]);
      if (!collapsed.has(key)) category.channels.forEach((channel) => section.appendChild(channelRow(channel)));
      host.appendChild(section);
    });
    if (layout.uncategorized.length) {
      const section = UI.el("section", { class: "ff-side-section" }, [sectionHead(T("Channel.Channels"), "uncat")]);
      if (!collapsed.has("uncat")) layout.uncategorized.forEach((channel) => section.appendChild(channelRow(channel)));
      host.appendChild(section);
    }
    if (C.state.isOwner) {
      const add = UI.el("button", { type: "button", class: "ff-side-item ff-add" }, [
        UI.el("span", { class: "ff-side-ico", text: "+" }), UI.el("span", { class: "ff-side-label", text: T("Channel.AddChannel") })]);
      add.addEventListener("click", () => createChannel({}));
      const addSection = UI.el("button", { type: "button", class: "ff-side-item ff-add" }, [
        UI.el("span", { class: "ff-side-ico", text: "+" }), UI.el("span", { class: "ff-side-label", text: T("Channel.AddSection") })]);
      addSection.addEventListener("click", () => categoryDialog(null));
      host.appendChild(UI.el("div", { class: "cm-owner-actions ws-owner-actions" }, [add, addSection]));
    }
    C.emit("SidebarRendered");
  };

  C.createChannelDialog = createChannel;
  C.on("Unread", C.renderSidebar);
  C.on("Voice", C.renderSidebar);
})();
