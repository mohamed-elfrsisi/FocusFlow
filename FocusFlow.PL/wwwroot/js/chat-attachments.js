/* Shared chat attachments: upload any image, audio or file and render it inside a message. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }

  const ENDPOINT = "/chat/attachments";
  const MAX = 20 * 1024 * 1024;
  const ACCEPT = "image/*,audio/*,video/mp4,.pdf,.doc,.docx,.ppt,.pptx,.xls,.xlsx,.txt,.csv,.zip";
  const ICON_ATTACH = '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M21.44 11.05l-9.19 9.19a6 6 0 0 1-8.49-8.49l9.19-9.19a4 4 0 0 1 5.66 5.66l-9.2 9.19a2 2 0 0 1-2.83-2.83l8.49-8.48"/></svg>';
  const ICON_MIC = '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M12 1a3 3 0 0 0-3 3v8a3 3 0 0 0 6 0V4a3 3 0 0 0-3-3z"/><path d="M19 10v2a7 7 0 0 1-14 0v-2"/><line x1="12" y1="19" x2="12" y2="23"/><line x1="8" y1="23" x2="16" y2="23"/></svg>';
  const ICON_STOP = '<svg viewBox="0 0 24 24" width="18" height="18" fill="currentColor" aria-hidden="true"><rect x="6" y="6" width="12" height="12" rx="2"/></svg>';

  function toast(message, type) {
    if (window.UI && UI.toast) UI.toast(message, type || "error");
  }

  function upload(file) {
    if (!file) return Promise.reject(new Error(T("Attach.ChooseFile")));
    if (file.size > MAX) return Promise.reject(new Error(T("Attach.Size")));
    const form = new FormData();
    form.append("file", file, file.name);
    return Api.upload(ENDPOINT, form);
  }

  function mount(container, input) {
    if (!container || !input) return { file: () => null, clear: () => {}, button: null, input: null };

    const state = { file: null };
    const fileInput = UI.el("input", { type: "file", accept: ACCEPT, hidden: true, "aria-hidden": "true" });
    const button = UI.el("button", {
      type: "button", class: "btn btn-ghost chat-attach-btn",
      title: T("Attach.Attach"), "aria-label": T("Attach.Attach"), html: ICON_ATTACH
    });
    const voiceButton = UI.el("button", {
      type: "button", class: "btn btn-ghost chat-attach-btn",
      title: T("Attach.Record"), "aria-label": T("Attach.Record"), html: ICON_MIC
    });
    const chip = UI.el("span", { class: "chat-attach-chip", hidden: true });
    const chipName = UI.el("span", { class: "chat-attach-name" });
    const chipRemove = UI.el("button", { type: "button", class: "chat-attach-remove", title: T("Attach.Remove"), "aria-label": T("Attach.Remove"), text: "×" });
    chip.append(chipName, chipRemove);

    let recorder = null;
    let recorderStream = null;
    let chunks = [];

    function clear() {
      state.file = null;
      fileInput.value = "";
      chip.hidden = true;
      chipName.textContent = "";
    }

    function choose(file) {
      if (!file) return clear();
      if (file.size > MAX) {
        toast(T("Attach.Size"), "error");
        return clear();
      }
      state.file = file;
      chipName.textContent = file.name;
      chip.hidden = false;
    }

    function openPicker(accept) {
      fileInput.setAttribute("accept", accept);
      fileInput.value = "";
      fileInput.click();
    }

    function setRecording(on) {
      voiceButton.classList.toggle("recording", on);
      voiceButton.innerHTML = on ? ICON_STOP : ICON_MIC;
      voiceButton.title = on ? T("Attach.Stop") : T("Attach.Record");
      voiceButton.setAttribute("aria-label", on ? T("Attach.Stop") : T("Attach.Record"));
    }

    async function toggleRecording() {
      if (recorder) {
        try { recorder.stop(); } catch { /* already stopped */ }
        return;
      }

      if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia || typeof MediaRecorder === "undefined") {
        toast(T("Attach.NoVoice"), "error");
        return;
      }

      try {
        recorderStream = await navigator.mediaDevices.getUserMedia({ audio: true });
        const preferred = ["audio/webm;codecs=opus", "audio/webm", "audio/ogg;codecs=opus", "audio/mp4"];
        const mime = preferred.find((type) => MediaRecorder.isTypeSupported && MediaRecorder.isTypeSupported(type)) || "";
        recorder = mime ? new MediaRecorder(recorderStream, { mimeType: mime }) : new MediaRecorder(recorderStream);
        chunks = [];

        recorder.addEventListener("dataavailable", (event) => {
          if (event.data && event.data.size) chunks.push(event.data);
        });
        recorder.addEventListener("stop", () => {
          const type = recorder && recorder.mimeType ? recorder.mimeType : "audio/webm";
          if (recorderStream) recorderStream.getTracks().forEach((track) => track.stop());
          recorder = null;
          recorderStream = null;
          const blob = new Blob(chunks, { type });
          chunks = [];
          if (!blob.size) {
            setRecording(false);
            return;
          }
          const extension = type.includes("ogg") ? "ogg" : type.includes("mp4") || type.includes("m4a") ? "m4a" : type.includes("wav") ? "wav" : "webm";
          choose(new File([blob], "voice-" + Date.now() + "." + extension, { type }));
          setRecording(false);
        });

        recorder.start();
        setRecording(true);
      } catch (error) {
        if (recorderStream) recorderStream.getTracks().forEach((track) => track.stop());
        recorderStream = null;
        recorder = null;
        setRecording(false);
        toast(T("Attach.NoMic"), "error");
      }
    }

    button.addEventListener("click", () => openPicker(ACCEPT));
    voiceButton.addEventListener("click", toggleRecording);
    fileInput.addEventListener("change", () => choose(fileInput.files && fileInput.files[0]));
    chipRemove.addEventListener("click", clear);

    const submit = container.querySelector('button[type="submit"], .cm-send');
    container.insertBefore(button, submit || null);
    container.insertBefore(voiceButton, submit || null);
    container.insertBefore(fileInput, button);
    input.parentNode.insertBefore(chip, input);

    return {
      file: () => state.file,
      clear,
      button,
      input: fileInput
    };
  }

  function render(message) {
    if (!message || !message.attachmentUrl) return null;
    const url = message.attachmentUrl;
    const name = message.attachmentName || T("Attach.Attachment");
    const kind = message.attachmentKind || "file";

    if (kind === "image") {
      return UI.el("a", { class: "chat-attach chat-attach-image", href: url, target: "_blank", rel: "noopener" },
        UI.el("img", { src: url, alt: name, loading: "lazy" }));
    }

    if (kind === "audio") {
      return UI.el("div", { class: "chat-attach" }, [
        UI.el("audio", { controls: true, preload: "metadata", src: url }),
        UI.el("a", { class: "chat-attach-file", href: url, target: "_blank", rel: "noopener", download: name, text: "🎧 " + name })
      ]);
    }

    return UI.el("a", { class: "chat-attach-file", href: url, target: "_blank", rel: "noopener", download: name, text: "📄 " + name });
  }

  window.ChatAttachments = { mount, upload, render, MAX };
})();
